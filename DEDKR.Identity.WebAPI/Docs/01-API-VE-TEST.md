# Endpoint və qəbul testləri

Base: `/api/v1`. Login/refresh/logout birbaşa Keycloak OIDC; mərkəzi API yeni JWT yaratmır. Aşağıdakı testlər test realm, test DB və sınaq istifadəçiləri ilə aparılmalıdır.

| Method | Endpoint | Permission |
|---|---|---|
| GET | /auth/me | authenticated portal |
| GET | /applications/me | authenticated portal |
| GET | /applications/show-all, /show/{uid} | applications.manage |
| GET | /applications/options | applications.manage və ya roles.manage |
| POST | /applications/store | applications.manage |
| PUT | /applications/update/{uid} | applications.manage |
| DELETE | /applications/destroy/{uid} | applications.manage |
| POST | /applications/import/{clientId}, /adopt/{uid} | applications.manage |
| GET | /applications/sync-status/{uid} | applications.manage |
| POST | /applications/retry/{uid}, /reconcile/{uid} | applications.manage |
| GET | /users/show-all?search=&first=0&max=50, /users/show/{uid} | users.manage |
| POST | /users/store | users.manage |
| PUT | /users/update/{uid}, /users/reset-password/{uid} | users.manage |
| POST | /users/logout/{uid} | users.manage |
| DELETE | /users/destroy/{uid} | users.manage |
| GET, POST | /applications/{app}/roles | roles.manage |
| PUT, DELETE | /applications/{app}/roles/{role} | roles.manage |
| GET, PUT, DELETE | /applications/{app}/users/{user}/access | roles.manage |
| PUT, DELETE | /applications/{app}/users/{user}/roles/{role} | roles.manage |

`app` — MSSQL Application UID, `user` — Keycloak User UUID. `role` URL encoded, `admin`, `user` və ya custom role. Access permission ayrı verilir: role təyin olunması avtomatik access vermir. Direct role revoke inherited/group role-u ləğv etmir; GET access `hasDirectAccess`, `hasAccess`, `directRoles`, `effectiveRoles` fərqini göstərir. Keycloak group membership ayrıca Admin Console-da idarə edilir. Role name dəyişməzdir, description update edilə bilər. Mərkəzi idarəetmə rolları yalnız Keycloak admin tərəfindən verilir. Normal user password reset yalnız temporary password, öz şifrəsi Account Console vasitəsilə.

## Application Store body nümunəsi

```json
{"name":"Test Module","code":"test-module","clientId":"test-module","description":"Integration test","baseUrl":"http://localhost:3001","displayOrder":0,"isEnabled":true,"isVisible":true,"isUnderMaintenance":false}
```

Update body: `name`, `description`, `baseUrl`, `iconUrl`, `logoUrl`, `displayOrder`, `isEnabled`, `isVisible`, `isUnderMaintenance`, `version` (son GET-dən). `code` və `clientId` dəyişməzdir. `202` növbəyə qəbul deməkdir; `sync-status` ilə nəticəni yoxlayın. User store: `username`, `firstName`, `lastName`, `email`, `temporaryPassword`, `enabled`. Update: `firstName`, `lastName`, `email`, `enabled`. Reset: `temporaryPassword`. Role store: `name`, `description`; role update: `description`.

## Qəbul testləri (icra edilməyib)

- [ ] Backend `dotnet build`; EF migration, API start; Swagger açılır. Keycloak Admin REST service token işləyir.
- [ ] Portal `npm install && npm run build`; lokal dev start; login admin və adi istifadəçi; MFA/temporary password flow.
- [ ] Token yoxdur → 401; expired/wrong issuer/wrong audience/wrong azp → 401; düzgün portal tokeni, permission yoxdur → 403. Admin tokeni ilə lazım olan endpoints 200/201/202/204.
- [ ] Store → 202; MSSQL-də Application və Outbox; Worker → Synchronized; client UUID, ownership, PKCE, redirect, origins, admin/user, access role, scope və mapper yoxlanır.
- [ ] Update version köhnə → 409; doğru version → 202; Worker yeni config. İki eyni DB worker paralel işlədikdə təkrarlanma olmamalıdır.
- [ ] Test public client Import → Imported; Keycloak dəyişməyib. Adopt → AdoptionPending → Synchronized; ownership başqa UID-dirsə rədd; confidential/system client rədd.
- [ ] Keycloak testdə offline → retry; yenidən online → Synchronized. 12 retry bitdikdə manual retry. Reconcile əvvəldən synchronized app üçün provisioning hazırlayır.
- [ ] Adi istifadəçi yaradılır, ilk login şifrə dəyişir; update, reset, disable, logout və delete sınağı. Self, service account və central admin dəyişiklikləri 403. Duplicate username 409.
- [ ] Custom role create, description update, assign, revoke, delete. admin/user delete rədd. Composite və foreign role assignment rədd.
- [ ] Access grant olmadan module portalda yoxdur; access grant sonra yeni token → module görünür. Role və access ayrı yoxlanır. Access revoke sonra yeni tokenlə modul API 403. Group-inherited access ayrıca yoxlanır.
- [ ] Portal logout, refresh, yeni login; module login without second password (SSO); browser refresh; token local/session storage-da yoxdur. Module API unauthorized requests bloklanır. Keycloak session logout-dan sonra əvvəl verilən JWT-nin expiry davranışı yoxlanılır.
- [ ] Test application Delete → 202 → Synchronized, DB soft delete, owned Keycloak client silinir. `sync-status` deleted UID ilə də işləyir. Keycloak foreign client qorunur.
- [ ] Production öncəsi TLS, exact redirect/origin, service account minimal permissions, role scope audit, secret management, rate limiting/reverse-proxy limits, audit log retention, backup/restore, legacy user migration plan.
