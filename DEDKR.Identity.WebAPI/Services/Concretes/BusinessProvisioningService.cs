using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using DEDKR.Identity.WebAPI.DTOs.Keycloak;
using DEDKR.Identity.WebAPI.DTOs.User;
using DEDKR.Identity.WebAPI.Services.Abstracts;
using Microsoft.AspNetCore.Identity;
using Npgsql;
using NpgsqlTypes;
namespace DEDKR.Identity.WebAPI.Services.Concretes;

public sealed class BusinessProvisioningService(IConfiguration config, IKeycloakService kc, ICurrentUserService current, ILogger<BusinessProvisioningService> logger)
{
    private const string Link = "archive_parcel_user_id";
    private static readonly Dictionary<string,string> Apps = new() { ["digital-archive"]="ARCHIVE", ["parcel-neighbors"]="NEIGHBOR" };
    private NpgsqlConnection Connection() => new(config.GetConnectionString("AuthDb") ?? throw new InvalidOperationException("AuthDb connection not configured."));
    private static NpgsqlCommand Cmd(NpgsqlConnection c, NpgsqlTransaction? t, string sql) => new(sql,c,t);
    private static void P(NpgsqlCommand c, string name, NpgsqlDbType type, object? value) => c.Parameters.Add(name,type).Value=value??DBNull.Value;
    private static async Task<List<Dictionary<string,object?>>> Rows(NpgsqlCommand cmd, CancellationToken ct)
    {
        await using var r=await cmd.ExecuteReaderAsync(ct); var rows=new List<Dictionary<string,object?>>();
        while(await r.ReadAsync(ct)) { var row=new Dictionary<string,object?>(); for(var i=0;i<r.FieldCount;i++) row[r.GetName(i)]=r.IsDBNull(i)?null:r.GetValue(i); rows.Add(row); }
        return rows;
    }
    public async Task<object> DictionariesAsync(CancellationToken ct)
    {
        await using var c=Connection(); await c.OpenAsync(ct);
        async Task<object> Read(string sql) { await using var q=Cmd(c,null,sql); return await Rows(q,ct); }
        return new {
            offices=await Read("SELECT reg_office_id, office_code, office_name FROM archive_external.tbl_region_office WHERE is_active ORDER BY office_name"),
            departments=await Read("SELECT department_id, department_name FROM public.tbl_departments WHERE is_active ORDER BY department_name"),
            divisions=await Read("SELECT division_id, division_name, department_id, reg_office_id FROM public.tbl_divisions WHERE is_active ORDER BY division_name"),
            positions=await Read("SELECT position_id, position_name FROM public.tbl_positions WHERE is_active ORDER BY position_name"),
            staffAssignments=await Read("SELECT assignment_id, reg_office_id, department_id, division_id, position_id FROM public.tbl_staff_assignments WHERE is_active ORDER BY assignment_id"),
            applications=await Read("SELECT id, code, name FROM public.auth_applications WHERE is_active AND code IN ('ARCHIVE','NEIGHBOR') ORDER BY id"),
            roles=await Read("SELECT id, code, name FROM public.auth_roles WHERE code IN ('Administrator','app_user') ORDER BY id")
        };
    }
    public async Task<object> ProfilesAsync(string? username, CancellationToken ct)
    {
        await using var c=Connection(); await c.OpenAsync(ct);
        await using var q=Cmd(c,null,"SELECT u.id, u.username, u.full_name, u.assignment_id, u.manager_user_id, u.region_code, u.is_active, COALESCE((SELECT json_agg(json_build_object('clientId', CASE a.code WHEN 'ARCHIVE' THEN 'digital-archive' ELSE 'parcel-neighbors' END, 'role', CASE r.code WHEN 'Administrator' THEN 'admin' ELSE 'user' END, 'regOfficeId', ar.reg_office_id)) FROM public.auth_user_app_roles ar JOIN public.auth_applications a ON a.id=ar.application_id AND a.is_active JOIN public.auth_roles r ON r.id=ar.role_id WHERE ar.user_id=u.id AND ar.is_active AND a.code IN ('ARCHIVE','NEIGHBOR') AND r.code IN ('Administrator','app_user'))::text,'[]') AS applications FROM public.auth_users u WHERE (@username IS NULL OR lower(u.username)=lower(@username)) ORDER BY u.username LIMIT 200");
        P(q,"username",NpgsqlDbType.Text,string.IsNullOrWhiteSpace(username)?null:username.Trim()); var rows=await Rows(q,ct); foreach(var row in rows) row["applications"]=JsonSerializer.Deserialize<JsonElement>((string)row["applications"]!); return rows;
    }
    private async Task<JsonElement> RequireOrdinaryUser(Guid uid, CancellationToken ct)
    {
        var raw=await kc.GetAsync<JsonElement>($"users/{uid}",ct);
        var username=raw.GetProperty("username").GetString()??"";
        if(uid==current.Uid || username.StartsWith("service-account-",StringComparison.OrdinalIgnoreCase) || raw.TryGetProperty("serviceAccountClientId",out var sa) && sa.ValueKind==JsonValueKind.String) throw new ManagementForbiddenException();
        foreach(var name in new[]{"dedkr-identity-api","realm-management"}) {
            var client=await kc.GetClientByClientIdAsync(name,ct)??throw new InvalidOperationException("Management client missing.");
            var roles=await kc.GetAsync<KeycloakRoleDTO[]>($"users/{uid}/role-mappings/clients/{client.Id}/composite",ct);
            if(roles.Any(r=>name=="realm-management" || r.Name is "users.manage" or "roles.manage" or "applications.manage")) throw new ManagementForbiddenException();
        }
        var realmRoles=await kc.GetAsync<KeycloakRoleDTO[]>($"users/{uid}/role-mappings/realm/composite",ct);
        if(realmRoles.Any(r=>r.Name is "admin" or "identity-admin")) throw new ManagementForbiddenException();
        return raw;
    }
    private static Dictionary<string,string[]> Attrs(JsonElement user) => user.TryGetProperty("attributes",out var a) && a.ValueKind==JsonValueKind.Object ? a.Deserialize<Dictionary<string,string[]>>()??new() : new();
    private static object Representation(JsonElement raw, Dictionary<string,string[]> attrs, bool enabled) => new {
        username=raw.GetProperty("username").GetString(), firstName=raw.TryGetProperty("firstName",out var f)?f.GetString():null,
        lastName=raw.TryGetProperty("lastName",out var l)?l.GetString():null, email=raw.TryGetProperty("email",out var e)?e.GetString():null,
        emailVerified=raw.TryGetProperty("emailVerified",out var v)&&v.ValueKind==JsonValueKind.True, enabled, attributes=attrs,
        requiredActions=raw.TryGetProperty("requiredActions",out var ra)?ra.Deserialize<string[]>()??[]:Array.Empty<string>()
    };
    private async Task SetDirectRoles(Guid uid, string clientId, string[] managed, string? wanted, CancellationToken ct)
    {
        var client=await kc.GetClientByClientIdAsync(clientId,ct)??throw new InvalidOperationException("Client missing: "+clientId);
        var path=$"users/{uid}/role-mappings/clients/{client.Id}";
        var direct=await kc.GetAsync<KeycloakRoleDTO[]>(path,ct);
        var remove=direct.Where(x=>managed.Contains(x.Name)&&x.Name!=wanted).ToArray();
        if(remove.Length>0) await kc.SendAdminAsync(HttpMethod.Delete,path,remove,ct);
        if(wanted is not null && direct.All(x=>x.Name!=wanted)) {
            var role=await kc.GetAsync<KeycloakRoleDTO>($"clients/{client.Id}/roles/{Uri.EscapeDataString(wanted)}",ct);
            if(!role.ClientRole || role.ContainerId!=client.Id.ToString() || !managed.Contains(role.Name)) throw new InvalidOperationException("Unexpected role.");
            await kc.SendAdminAsync(HttpMethod.Post,path,new[]{role},ct);
        }
    }
    private async Task VerifyRoles(Guid uid, BusinessAssignmentDTO[] desired,CancellationToken ct)
    {
        foreach(var pair in Apps) {
            var client=await kc.GetClientByClientIdAsync(pair.Key,ct)??throw new InvalidOperationException("Client missing.");
            var actual=await kc.GetAsync<KeycloakRoleDTO[]>($"users/{uid}/role-mappings/clients/{client.Id}/composite",ct);
            var wanted=desired.SingleOrDefault(x=>x.ClientId==pair.Key)?.Role;
            if(!actual.Where(r=>r.Name is "admin" or "user").Select(r=>r.Name).OrderBy(x=>x).SequenceEqual(wanted is null?Array.Empty<string>():new[]{wanted})) throw new InvalidOperationException("Inherited or conflicting role: "+pair.Key);
        }
        foreach(var name in new[]{"dedkr-identity-api","dedkr-apps"}) {
            var client=await kc.GetClientByClientIdAsync(name,ct)??throw new InvalidOperationException("Client missing.");
            var roles=await kc.GetAsync<KeycloakRoleDTO[]>($"users/{uid}/role-mappings/clients/{client.Id}/composite",ct);
            foreach(var app in Apps.Keys) if(roles.Any(x=>x.Name==(name=="dedkr-apps"?app:app+".access"))!=desired.Any(x=>x.ClientId==app)) throw new InvalidOperationException("Conflicting inherited application access.");
        }
    }
    public async Task<object> ProvisionAsync(Guid uid, BusinessProfileDTO dto,CancellationToken ct)
    {
        if(dto.Applications is null || dto.Applications.Any(a=>a is null || !Apps.ContainsKey(a.ClientId)||a.Role is not ("admin" or "user")||a.RegOfficeId<=0)||dto.Applications.Select(a=>a.ClientId).Distinct().Count()!=dto.Applications.Length) throw new ArgumentException("Invalid or repeated application assignment.");
        if(dto.FullName.Trim().Length==0 || dto.AssignmentId<=0) throw new ArgumentException("Staff assignment and full name required.");
        await using var c=Connection(); await c.OpenAsync(ct); await using var tx=await c.BeginTransactionAsync(IsolationLevel.ReadCommitted,ct);
        // Serialize provisioning (across Identity API instances); no schema changes.
        await using(var l=Cmd(c,tx,"SELECT pg_advisory_xact_lock(672731, 1)")) await l.ExecuteNonQueryAsync(ct);
        var raw=await RequireOrdinaryUser(uid,ct); var username=raw.GetProperty("username").GetString()!;
        if(username.Length>100) throw new ArgumentException("Username exceeds DB limit.");
        var attrs=Attrs(raw);
        if(!attrs.TryGetValue("fin",out var fin)||fin.Length!=1||fin[0]!=dto.Fin) throw new InvalidOperationException("Keycloak FİN must be verified by administrator and match the business profile.");
        long id=0;
        await using(var q=Cmd(c,tx,"SELECT id, username, pin FROM public.auth_users WHERE lower(username)=lower(@u) OR pin=@pin FOR UPDATE")) {
            q.Parameters.AddWithValue("u",username); q.Parameters.AddWithValue("pin",dto.Fin);
            var rows=await Rows(q,ct);
            if(rows.Count>1) throw new InvalidOperationException("Username/FİN conflict.");
            if(rows.Count==1) {
                var row=rows[0]; id=Convert.ToInt64(row["id"]);
                if(!Equals(row["username"],username)||!Equals(row["pin"],dto.Fin)||dto.ExistingUserId!=id) throw new InvalidOperationException("Explicit existing profile ID, exact username and FİN must match. No automatic link.");
            } else if(dto.ExistingUserId.HasValue) throw new InvalidOperationException("Existing profile not found.");
        }
        if(attrs.TryGetValue(Link,out var old) && (old.Length!=1 || !long.TryParse(old[0],out var oldId)||oldId!=id)) throw new InvalidOperationException("Existing binding differs. Administrative reconciliation required.");
        if(id>int.MaxValue) throw new InvalidOperationException("User ID exceeds existing Parcel integer limit.");
        await using(var q=Cmd(c,tx,"SELECT 1 FROM public.tbl_staff_assignments sa JOIN archive_external.tbl_region_office o ON o.reg_office_id=sa.reg_office_id AND o.is_active JOIN public.tbl_positions p ON p.position_id=sa.position_id AND p.is_active WHERE sa.assignment_id=@id AND sa.is_active")) {
            q.Parameters.AddWithValue("id",dto.AssignmentId); if(await q.ExecuteScalarAsync(ct) is null) throw new ArgumentException("Invalid staff assignment."); }
        if(dto.ManagerUserId.HasValue) {
            if(dto.ManagerUserId==id) throw new ArgumentException("Self manager not allowed.");
            if(id>0) { await using var chain=Cmd(c,tx,"WITH RECURSIVE managers(id, manager_user_id) AS (SELECT id,manager_user_id FROM public.auth_users WHERE id=@manager UNION SELECT u.id,u.manager_user_id FROM public.auth_users u JOIN managers m ON u.id=m.manager_user_id) SELECT 1 FROM managers WHERE id=@id LIMIT 1"); chain.Parameters.AddWithValue("manager",dto.ManagerUserId.Value); chain.Parameters.AddWithValue("id",id); if(await chain.ExecuteScalarAsync(ct) is not null) throw new ArgumentException("Manager cycle not allowed."); }
            await using var q=Cmd(c,tx,"SELECT 1 FROM public.auth_users WHERE id=@id AND is_active"); q.Parameters.AddWithValue("id",dto.ManagerUserId.Value); if(await q.ExecuteScalarAsync(ct) is null) throw new ArgumentException("Invalid manager."); }
        var assignments=new List<(int app,int role,long office)>();
        foreach(var a in dto.Applications) {
            await using var q=Cmd(c,tx,"SELECT a.id AS app_id,r.id AS role_id FROM public.auth_applications a CROSS JOIN public.auth_roles r JOIN archive_external.tbl_region_office o ON o.reg_office_id=@office AND o.is_active WHERE a.code=@app AND a.is_active AND r.code=@role");
            q.Parameters.AddWithValue("app",Apps[a.ClientId]); q.Parameters.AddWithValue("role",a.Role=="admin"?"Administrator":"app_user"); q.Parameters.AddWithValue("office",a.RegOfficeId);
            var rows=await Rows(q,ct); if(rows.Count!=1) throw new ArgumentException("Invalid application/role/office dictionary."); assignments.Add((Convert.ToInt32(rows[0]["app_id"]),Convert.ToInt32(rows[0]["role_id"]),a.RegOfficeId));
        }
        // Disable and logout before changing any bindings. On failure, account remains disabled; retry with verified profile ID.
        await kc.SendAdminAsync(HttpMethod.Put,$"users/{uid}",Representation(raw,attrs,false),ct);
        await kc.SendAdminAsync(HttpMethod.Post,$"users/{uid}/logout",null,ct);
        if(id==0) {
            await using var q=Cmd(c,tx,"INSERT INTO public.auth_users(username,password_hash,full_name,pin,assignment_id,manager_user_id,region_code,is_active) VALUES(@u,@hash,@name,@pin,@assignment,@manager,@region,@active) RETURNING id");
            q.Parameters.AddWithValue("u",username); q.Parameters.AddWithValue("hash",new PasswordHasher<object>().HashPassword(new object(),Convert.ToHexString(RandomNumberGenerator.GetBytes(48)))); q.Parameters.AddWithValue("pin",dto.Fin);
            Fill(q,dto); id=Convert.ToInt64(await q.ExecuteScalarAsync(ct)); if(id<=0||id>int.MaxValue) throw new InvalidOperationException("Generated ID exceeds DB compatibility.");
        } else {
            await using var q=Cmd(c,tx,"UPDATE public.auth_users SET full_name=@name,assignment_id=@assignment,manager_user_id=@manager,region_code=@region,is_active=@active WHERE id=@id"); q.Parameters.AddWithValue("id",id); Fill(q,dto); await q.ExecuteNonQueryAsync(ct);
        }
        await using(var q=Cmd(c,tx,"UPDATE public.auth_user_app_roles SET is_active=false WHERE user_id=@id AND application_id IN (SELECT id FROM public.auth_applications WHERE code IN ('ARCHIVE','NEIGHBOR'))")) {q.Parameters.AddWithValue("id",id);await q.ExecuteNonQueryAsync(ct);}
        foreach(var a in assignments) {
            await using var q=Cmd(c,tx,"INSERT INTO public.auth_user_app_roles(user_id,application_id,role_id,reg_office_id,is_active) VALUES(@id,@app,@role,@office,true) ON CONFLICT(user_id,application_id,role_id) DO UPDATE SET reg_office_id=EXCLUDED.reg_office_id,is_active=true");
            q.Parameters.AddWithValue("id",id);q.Parameters.AddWithValue("app",a.app);q.Parameters.AddWithValue("role",a.role);q.Parameters.AddWithValue("office",a.office);await q.ExecuteNonQueryAsync(ct);
        }
        // Remove redundant direct access grants; composites supply permissions and portal cards.
        await SetDirectRoles(uid,"dedkr-identity-api",Apps.Keys.Select(x=>x+".access").ToArray(),null,ct);
        await SetDirectRoles(uid,"dedkr-apps",Apps.Keys.ToArray(),null,ct);
        foreach(var app in Apps.Keys) await SetDirectRoles(uid,app,["admin","user"],dto.Applications.SingleOrDefault(x=>x.ClientId==app)?.Role,ct);
        await VerifyRoles(uid,dto.Applications,ct);
        await tx.CommitAsync(ct);
        attrs[Link]=[id.ToString(CultureInfo.InvariantCulture)];
        await kc.SendAdminAsync(HttpMethod.Put,$"users/{uid}",Representation(raw,attrs,dto.Enabled),ct);
        logger.LogInformation("Business profile provisioned for {User} by {Actor}",uid,current.Uid);
        return new { subject=uid, localUserId=id, enabled=dto.Enabled, applications=dto.Applications };
    }
    private static void Fill(NpgsqlCommand q,BusinessProfileDTO dto) {
        q.Parameters.AddWithValue("name",dto.FullName.Trim()); q.Parameters.AddWithValue("assignment",dto.AssignmentId); P(q,"manager",NpgsqlDbType.Bigint,dto.ManagerUserId);P(q,"region",NpgsqlDbType.Text,dto.RegionCode);q.Parameters.AddWithValue("active",dto.Enabled);
    }
}
