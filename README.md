# DEDKR.Identity.WebAPI — 17.12.2026

Tam bərpa edilmiş solution (.NET 8, MSSQL, EF Core, Keycloak).

## Mənbələr
- DEDKR.Identity.WebAPI(5).zip — əsas layihə və csproj
- appsettings.zip — daha yeni backend mənbələri, controller/service/repository və migration-lar
- DEDKR.Archive.Parcel.Keycloak.Integration.zip — ortaq frontend modullarının qorunması və inteqrasiya
- DEDKR.Dynamic.Keycloak.Portal.Update.zip — Keycloak-dan dinamik modul kataloqu
- DEDKR.Identity(4).zip — orijinal solution
- realm-export.json və DedkrPortalFront.zip — konfiqurasiya və frontend müqaviləsinin yoxlanılması

Yerli kompüterdə arxivlərdən sonra edilmiş, ayrıca göndərilməmiş dəyişikliklər bərpa edilməyib. bin/obj və IDE user faylları çıxarılıb. Mənbə arxitekturası saxlanılıb. Köhnə Docs fayllarında əvvəlki mərhələlərin təlimatları ola bilər; portal üçün bu README-ni əsas götürün.

## Lokal işə salma (CMD)

```cmd
cd DEDKR.Identity.WebAPI
dotnet user-secrets set "Keycloak:ClientSecret" "YOUR_ADMIN_CLIENT_SECRET"
dotnet user-secrets set "ConnectionStrings:IdentityDb" "YOUR_EXISTING_MSSQL_CONNECTION_STRING"
dotnet dev-certs https --trust
dotnet restore
dotnet build
dotnet run --launch-profile https
```

Əgər müəssisə IT qaydaları birbaşa daxili Keycloak bağlantısına icazə verirsə və proxy metadata/admin çağırışlarına mane olursa, yalnız lokal Development mühitində:

```cmd
dotnet user-secrets set "Keycloak:DirectMetadataConnection" "true"
dotnet user-secrets set "Keycloak:DirectAdminConnection" "true"
```

JWT imzası, issuer, audience, lifetime və azp yoxlanması aktiv saxlanılıb. HTTP Keycloak ünvanı yalnız lokal/izolyasiya edilmiş test üçündür; production HTTPS tələb edir. Mövcud MSSQL migration-ları saxlanılıb, yeni migration yoxdur. Mövcud DB-yə migration tətbiq etməzdən əvvəl ehtiyat nüsxə alın; avtomatik tətbiq etməyin. Köhnə outbox worker mövcud arxitekturanın hissəsidir, startup-dan əvvəl gözləyən əməliyyatları yoxlayın.

## Portal inteqrasiyası
- Swagger: https://localhost:7130/swagger
- GET /api/v1/auth/me — profil, apps, roles, permissions
- GET /api/v1/applications/me — Keycloak client Home URL və .access permission əsasında ayrı modul kartları
- Login/refresh/logout birbaşa Keycloak JS adapter vasitəsilə frontend-də işləyir.
- Admin API client: dedkr-identity-admin; audience: dedkr-identity-api; azp: dedkr-portal.
- digital-archive və parcel-neighbors kartlarının URL-i Keycloak Home URL-dən gəlir. Export-da olan URL-lər lokal ExternalModules konfiqurasiyasına da köçürülüb. Həqiqi frontend route-larını ayrıca yoxlayın.
- Yeni modullar üçün Keycloak-da müvafiq client, Home URL, .access rolu və portal role scope mapping lazımdır.

## Yoxlama vəziyyəti
Arxiv bütövlüyü, project/solution faylları, JSON və portal endpoint uyğunluğu statik yoxlanılıb. Bu mühitdə .NET SDK olmadığı üçün build və canlı Keycloak/MSSQL testləri aparılmayıb. Heç bir server və DB dəyişdirilməyib.
