# Shopera — Phase 1 Delivery Report

## Baseline
- Source of truth: user-provided `Shopera.zip`.
- Branch in supplied archive: `develop`.
- Baseline HEAD: `8f414057afa6db9de8252641a4003f2dfe2c6647`.
- Phase 0 source files were not used as a replacement baseline; this phase starts from the original supplied archive.

## Implemented
1. All four projects now inherit `TargetFramework=net10.0` from `Directory.Build.props`.
2. Centralized common compiler/build settings: nullable, implicit usings, C# 14, deterministic builds and .NET analyzers.
3. Added `Directory.Packages.props` for Central Package Management.
4. Aligned Microsoft ASP.NET Core Identity, JWT, EF Core, SQL Server and EF tooling package references to `10.0.14`.
5. Removed the legacy `Microsoft.AspNetCore.Identity` 2.3.1 package references and replaced the Application dependency with `Microsoft.Extensions.Identity.Core` 10.0.14; Identity's EF Core adapter is `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.14.
6. Removed unused/duplicate direct package references: legacy Diagnostics.EntityFrameworkCore, redundant API EF Design, API FluentValidation DI extension, API Microsoft.AspNetCore.OpenApi (the current API uses Swashbuckle), and obsolete System.Collections 4.3.0.
7. Upgraded Swashbuckle to 10.3.1 and updated the JWT security requirement configuration to its Microsoft.OpenApi v2 API.
8. Added `global.json` requesting stable .NET SDK 10.0.100 with `latestFeature` roll-forward.
9. Added a non-secret `appsettings.json`; updated Development CORS origin configuration.
10. Added fail-fast validation for database connection string, JWT issuer/audience/key and explicit CORS origins. The JWT key must be at least 32 UTF-8 bytes.
11. Removed duplicate role-seeding invocation from API startup; retained the existing RoleSeeder implementation for the dedicated Identity/security phase.
12. Enabled HTTPS redirection and added explicit authorization service registration.
13. Expanded `.gitignore` for local secret/config files.
14. Added setup/build/configuration documentation in `README.md`.

## Important compatibility choices
- `Swashbuckle.AspNetCore` 10.3.1 uses `Microsoft.OpenApi` v2. The API's old `Microsoft.OpenApi.Models` and `OpenApiReference` pattern was replaced with `OpenApiSecuritySchemeReference` and the callback-based `AddSecurityRequirement`.
- `Microsoft.AspNetCore.OpenApi` was not retained because this project uses Swashbuckle's `AddSwaggerGen` pipeline; avoid maintaining two OpenAPI generation paths.
- The current Domain-to-Identity coupling remains intentionally unchanged in this phase; removing it is part of Phase 2.
- Existing EF migrations and domain behavior were not modified.

## Validation performed
- All four `.csproj` files parse as XML.
- Every project inherits `net10.0` from the shared props file.
- Package references use central package management; no project-local Version attributes remain.
- All referenced central package IDs have a central version entry.
- JSON configuration files parse.
- ZIP archive integrity verified after packaging.
- The runtime environment used to prepare this deliverable has no .NET SDK (`dotnet` executable unavailable). Therefore `dotnet restore`, `dotnet build`, EF tooling and API startup were not run. This is explicitly not represented as a successful build.

## Known issues not addressed in Phase 1
- Phase 0 identified incomplete cart/checkout DI registrations and missing cart DbSets; these are application/Infrastructure integration issues scheduled for subsequent phases.
- Domain still references ASP.NET Identity and entities remain anemic; Phase 2 will address DDD boundaries.
- Payment is not integrated; the current checkout behavior is unsafe to expose in production until Phase 8.
- Database migration compatibility must be validated against a copy of the actual SQL Server database in Phase 4.
- No automated tests were added, per the user's instruction.

## Local verification commands

```powershell
dotnet --info
dotnet restore .\Shopera.sln
dotnet build .\Shopera.sln --no-restore
```

Configuration instructions are in `README.md`.

## Version source references (checked 2026-11-02)

- .NET 10.0.14 servicing release notes: https://github.com/dotnet/core/blob/main/release-notes/10.0/10.0.14/10.0.14.md
- EF Core SQL Server 10.0.14: https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.SqlServer/10.0.14
- EF Core Design 10.0.14: https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Design/10.0.14
- EF Core Tools 10.0.14: https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Tools/10.0.14
- ASP.NET Core Identity EF Core 10.0.14: https://www.nuget.org/packages/Microsoft.AspNetCore.Identity.EntityFrameworkCore/10.0.14
- JWT Bearer 10.0.14: https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.JwtBearer/10.0.14
- Swashbuckle 10.3.1: https://www.nuget.org/packages/Swashbuckle.AspNetCore/10.3.1
- Official Swashbuckle v10 migration guide: https://github.com/domaindrivendev/Swashbuckle.AspNetCore/blob/master/docs/migrating-to-v10.md
