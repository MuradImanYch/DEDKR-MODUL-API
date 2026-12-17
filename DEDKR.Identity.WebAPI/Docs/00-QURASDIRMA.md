# DEDKR Identity — backend yeniləməsi və portal

## 1. ZIP-in tərkibi və tətbiqi

Baza: 16.12.2026 tarixli `Workers.zip`. Backend üçün yalnız yeni və dəyişdirilmiş fayllar orijinal qovluq strukturu ilə verilir. Mövcud `.csproj`, migrations və digər fayllar saxlanılır. ZIP-dəki backend qovluqlarını `DEDKR.Identity.WebAPI` layihəsinin kökünə (Program.cs olan qovluğa) kopyalayın. `Portal/` ayrıca yeni Vite/JavaScript layihəsidir: onu backend-dən kənarda, məsələn, `DEDKR.Identity.Portal` qovluğuna çıxarın. `Docs/` təlimatdır. Əvvəlcə git branch və DB backup yaradın; test realm-də yoxlayın. Mövcud production realm-i avtomatik dəyişdirən skript yoxdur.

```powershell
# Mövcud backend layihəsinin qovluğunda:
git status
git switch -c feature/identity-management-final
dotnet restore
dotnet build
```

MSSQL provider və ilkin `20261216081002_InitialSqlServer` migration saxlanılır; DB modelinə yeni sütun/cədvəl əlavə edilməyib. Mövcud layihədə EF Core 8, SQL Server provider, JwtBearer və Swagger paketləri olmalıdır. İlk migration hələ tətbiq edilməyibsə `dotnet ef database update` icra edin. Əvvəlcə doğru connection string və hədəf DB-ni yoxlayın. Keycloak-ın öz DB-si deyil, Identity üçün ayrıca DB.

```powershell
# Yalnız lokal development. Placeholder-ları öz təhlükəsiz dəyərlərinizlə əvəz edin.
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ConnectionStrings__IdentityDb = '<IDENTITY_MSSQL_CONNECTION_STRING>'
$env:Keycloak__ClientSecret = '<DEDKR_IDENTITY_ADMIN_SECRET>'
$env:Keycloak__HostName = 'http://10.11.1.88:8080'
$env:Keycloak__RealmName = 'dedkr-prod'
$env:Keycloak__ClientId = 'dedkr-identity-admin'
$env:Keycloak__Audience = 'dedkr-identity-api'
$env:Keycloak__AllowedAuthorizedParties__0 = 'dedkr-portal'
$env:AllowedOrigins__0 = 'http://localhost:3000'
# Migrations tətbiq edilməyibsə: dotnet ef database update
# launchSettings-dəki portlarla konflikt yaranmaması üçün:
dotnet run --no-launch-profile --urls http://localhost:5080
```

Real secret-ləri terminal tarixçəsinə, git və appsettings.json-a yazmayın; lokalda Secret Manager, serverdə secret store istifadə edin. HTTP yalnız mövcud daxili test mühiti üçündür; production-da Keycloak, API və portal HTTPS olmalıdır. Serverdə `AllowedHosts`, CORS, reverse proxy və HTTPS yönləndirməsini ayrıca konfiqurasiya edin. Development-da yalnız loopback HTTP Base URL-lər qəbul edilir; production modullarında HTTPS tələb edilir.

## 2. Keycloak — dəyişməz qalan əsas client-lər

Realm `dedkr-prod` (test üçün mümkün olduqda ayrı realm). Mövcud client-lər silinmir. Portal tokeninin `iss`, `aud`, `azp` claim-ləri yoxlanılır.

| Client | Təyinat |
|---|---|
| dedkr-portal | Public SPA, Authorization Code + PKCE S256 |
| dedkr-identity-api | Mərkəzi API audience, permission client roles |
| dedkr-identity-admin | Confidential service account; yalnız serverdən Admin REST |
| dedkr-apps | Əvvəlki apps mapper ilə uyğunluq; yeni giriş qərarında əsas mənbə deyil |

**dedkr-portal:** Client authentication OFF, Standard flow ON, Direct access grants OFF, Implicit OFF, Service accounts OFF. PKCE S256. Valid redirect URIs `http://localhost:3000/`; valid post logout redirect URIs `http://localhost:3000/`; Web origins `http://localhost:3000`. Production-da yalnız real HTTPS ünvanlarını əlavə edin. Portalda mövcud audience mapper `dedkr-identity-api` olmalıdır. `permissions` adlı multi-valued access-token claim: User Client Role mapper, Client ID `dedkr-identity-api`, Token Claim Name `permissions`, JSON Type String, Multivalued ON, Add to access token ON. Scope mapping tələb olunan `dedkr-identity-api` rollarını və portalda göstərilən module role-larını əhatə etməlidir. Mövcud `roles`/`apps` mapper-lər saxlanıla bilər; API standart `resource_access` formasını da oxuyur. Portalın tokenində `azp=dedkr-portal` olmalıdır. Module tokeni mərkəzi API-yə buraxılmır (401).

**dedkr-identity-admin:** Client authentication ON, Service accounts ON, Standard flow OFF, Direct access grants OFF, Implicit OFF. Service account-da Keycloak `realm-management` client rollarından lazım olanları verin: `view-clients`, `manage-clients`, `query-clients`, `view-users`, `query-users`, `manage-users` (Keycloak versiyası/fine-grained admin permission modelinə uyğun). 26.8-də protocol mapper idarə etmək üçün əlavə `manage-realm` və ya uyğun delegasiya tələb oluna bilər; bunu yalnız ayrı test realm-də yoxlayıb minimum zəruri səlahiyyətlə tətbiq edin. `realm-admin` avtomatik verməyin. Service account secret frontend-ə heç vaxt göndərilmir. Effective service-account role scopes-u da yoxlayın.

**dedkr-identity-api:** Client roles-da `applications.manage`, `users.manage`, `roles.manage` rollarını yaradın (mövcuddursa təkrar yaratmayın). Test admininə üçünü də role mapping ilə verin. Bu mərkəzi idarəetmə rollarının yaradılması/təyin edilməsi Keycloak administratorunda qalır; yeni API yalnız konkret tətbiqə aid rolları və `<code>.access` icazəsini idarə edir. Adi istifadəçiyə mərkəzi rollar verməyin. Birinci admini və service account-u API ilə dəyişmək/silmək qorunur. Təşkilatın əlavə imtiyazlı realm rolları varsa mühafizə qaydasına əlavə edin.

## 3. Worker və tətbiq standartı

Yeni tətbiq: MSSQL Applications + Outbox (202), Worker Keycloak public client, `admin`/`user` rolları, `<code>.access` permission role (dedkr-identity-api altında), scope mapping və module audience/permissions mapper hazırlayır. `fullScopeAllowed=false`; modul tokenində yalnız lazım olan role scope mapping-lər olmalıdır. Default `roles` client scope Keycloak-ın standart `resource_access` mapper-i üçün saxlanılır; başqa mövcud mapper-lər və inherited scope-lar ayrıca audit edilməlidir. Provisioning tamamlanmadan app Synchronized sayılmır. Mövcud sinxron tətbiq üçün `POST /applications/reconcile/{uid}`; uğursuz əməliyyat üçün `POST /applications/retry/{uid}`. Maximum 12 avtomatik retry; sonra manual retry. SQL Server `sp_getapplock` eyni DB-ni istifadə edən Worker instanslarını seriallaşdırır. Köhnə outbox versiyaları atlanır. Processing status ayrıca DB-yə yazılmır; server logları və sync-status istifadə edilir. Xarici API ilə atomik transaction yoxdur, buna görə eventual consistency və idempotent retry nəzərdə tutulub.

Import/Adopt əvvəlki Public + Authorization Code + S256 qaydasını saxlayır; adopt zamanı module scope/mappers əlavə olunur və full scope məhdudlaşdırılır. Mövcud confidential `parcel-neighbors`, `digital-archive` client-ləri avtomatik public-ə çevrilmir! Əgər həqiqətən confidential server-side tətbiqdirsə, onu ayrıca BFF/Confidential inteqrasiya ilə saxlayın; SPA frontend üçün ayrıca public client və API audience seçin. Əvvəlcə testdə mövcud mapper, role scope və redirect-ləri müqayisə edin. `BaseUrl` absolute və təhlükəsiz olmalıdır. Import-only client portala çıxmır; Adopt tamamlandıqdan sonra `isVisible=true` edin. Silinmə client-i silir, MSSQL soft delete edir; mərkəzi `<code>.access` rolları qəsdən saxlanır (tarixi kod yenidən istifadə edilmir); lazımsız qalan role mappings-i Keycloak admini audit edib təmizləməlidir. Bu patch confidential client idarəetməsi, federation və legacy user migration üçün avtomatik dəyişiklik etmir.

## 4. Portal

```powershell
cd DEDKR.Identity.Portal
Copy-Item .env.example .env.local
# .env.local içində faktiki API/Keycloak URL-ni yoxlayın
npm install
npm run dev
```

`http://localhost:3000/` açın. İlk dəfə Keycloak login səhifəsi, sonra portal. Portalın admin menyuları token permission-larına əsasən göstərilir, amma əsas yoxlama serverdədir. Portal profil/şifrə üçün Keycloak Account Console-a keçir. Browser tokenləri yalnız adapter yaddaşında saxlanılır, localStorage/sessionStorage-a JWT yazılmır. Module linkinə token əlavə edilmir. Token refresh intervalı var. SSO logout digər tab-larda access token expiry/refresh zamanı hiss edilə bilər (iframe check söndürülüb); JWT exp bitənədək offline validation ilə qəbul oluna bilər. Vite build: `npm run build`, `dist/` HTTPS statik host-a deploy edilir. Vite env-lər public build-time config-dir, secret yazmayın.

Portal sadə yeni interfeysdir, əvvəlki frontend mənbə kodu göndərilmədiyi üçün onun dizaynını dəyişdirmir. Dependency lock faylı npm install zamanı yaranacaq. Production üçün dependency audit, CSP və HTTPS konfiqurasiyası, təşkilati logo, əlçatanlıq/UI yoxlaması edin.

## 5. Mövcud modul inteqrasiyası

Hər modul frontend öz client ID-si ilə Keycloak adapter istifadə etməlidir (portal tokenini kopyalamamalıdır). Auth callback `/auth/callback`, logout redirect `/login` — backend yeni public client-lər üçün bu ünvanları yaradır. Modul frontend-də hər iki route/SPA fallback təmin edilməlidir. Nümunə:

```js
import Keycloak from 'keycloak-js';
const kc = new Keycloak({url: KEYCLOAK_URL, realm: 'dedkr-prod', clientId: 'parcel-neighbors'});
await kc.init({onLoad:'login-required', pkceMethod:'S256', redirectUri: location.origin + '/auth/callback'});
await kc.updateToken(30);
// API request header: Authorization: Bearer <kc.token>
// Logout: kc.logout({redirectUri: location.origin + '/login'});
```

Bu nümunə yalnız həmin client Public SPA kimi konfiqurasiya edildikdə uyğundur; əvvəlki confidential client-in konfiqurasiyasını avtomatik dəyişməyin. Hər modul API öz JWT issuer, audience, signature, lifetime və azp-ni yoxlamalı, məsələn `permissions` daxilində `parcel-neighbors.access` və `resource_access.parcel-neighbors.roles` tələb etməlidir. Frontend linki/role check təhlükəsizlik sərhədi deyil. Modul API audience başqa client ID-dirsə, ayrıca audience mapper və API validation konfiqurasiya edin. Mərkəzi `/auth/me` yalnız portalın tokeni üçündür; modullar öz profil endpoint-i və ya token/userinfo istifadə edir. Legacy DB user-ləri Keycloak `sub` ilə map etmək, mövcud biznes məlumatları və audit identifikatorlarını qorumaq ayrıca layihə işidir; həmin mənbələr bu ZIP-də yoxdur.

## 6. Mənbələr və yoxlama məhdudiyyətləri

- https://www.keycloak.org/docs-api/26.8.1/rest-api/
- https://www.keycloak.org/securing-apps/javascript-adapter
- https://www.keycloak.org/docs/latest/upgrading/

Bu patch-də dəyişən C# faylları statik nəzərdən keçirilib. Orijinal arxivdə csproj yoxdur, mühitdə dotnet SDK yoxdur, buna görə C# compile və integration test icra edilməyib. Portal JS `node --check` keçib; npm registry DNS bağlantısı olmadığına görə dependency install/build icra edilməyib. Real Keycloak, MSSQL və modulların kodu əlçatan deyil. Production deployment-dən əvvəl aşağıdakı test siyahısını tam keçin.
