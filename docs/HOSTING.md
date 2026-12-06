# Hosting Aperture.api on MonsterASP

The API runs on the laptop for now, so each SQL statement crosses the internet (about 280-400 ms a round trip). The tenant databases are already on MonsterASP. When the API runs on MonsterASP too, it sits next to the databases and each statement takes a few milliseconds (audit finding PERF-08, open question 4). This page lists the steps. Publishing is the store owner's decision and is done by hand. Nothing here runs by itself.

## 1. Publish profile

1. In the MonsterASP control panel, create an ASP.NET Core site for the API. Note its HTTPS address (for example `https://<site>.runasp.net/`) and download its Web Deploy publish profile (`.publishsettings`).
2. In Visual Studio, right-click `Aperture.api` and choose **Publish**, then **Import Profile**, and pick the downloaded file. Keep these settings:
   - Configuration: `Release`
   - Target framework: `net10.0`
   - Deployment mode: `Framework-dependent` if the host has .NET 10, otherwise `Self-contained` for `win-x64`
3. The profile lands in `Aperture.api\Properties\PublishProfiles\`. It and the downloaded `.publishsettings` file hold the deploy password, so `.gitignore` keeps them out of git (`*.pubxml`, `*.publishsettings`).

## 2. Production configuration (names only)

`appsettings.json` and `appsettings.Development.json` hold the laptop's values and are not in git (`appsettings.example.json` shows their shape). On the host, set these keys in the site's **Application settings / environment variables** in the control panel. Use the double-underscore form, for example `ConnectionStrings__MasterCrm`. Never put the values in the repository or in a published `appsettings.json`.

| Key | What it is |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` (turns off Swagger and the development seed users) |
| `ConnectionStrings:MasterCrm` | The master database (companies, users, which database each store uses) |
| `ConnectionStrings:TenantCrm` | The template the API fills in for a store's own database |
| `TenantCredentials:TenantA:UserId`, `:Password` (and `TenantB`, `TenantC`) | Each store database's SQL login |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:Key`, `Jwt:ExpiresHours` | Sign-in tokens. `Jwt:Key` must be a new long random value on the host, not the development one |
| `Reports:OwnerPassword` | The owner password that locks the PDF reports |
| `Secrets:MasterKey` | Added by the encryption task in a later phase (one 32-byte key, Base64). Locally it lives in `dotnet user-secrets`; on the host it is set here like the others |
| `Logging:LogLevel:Default` | `Warning` on the host (the console logger slows a busy site) |

`ConnectionStrings:MasterCrmLocal`, `ConnectionStrings:TenantA_Aperture`, `TenantB_Aperture` and `TenantC_Aperture` are only for the tools on the laptop (`tools\Update-AllDatabases.ps1`, `tools\Invoke-AppSql.ps1`). The host does not need them.

## 3. Database migrations

Migrations stay a laptop step. Before publishing a version with a new migration, run `powershell -ExecutionPolicy Bypass -File tools\Update-AllDatabases.ps1` from the `Aperture CRM` folder. It applies the migration to master and to tenants A, B and C. The hosted API never changes the schema itself.

## 4. The client's Release build

- `Aperture\App.config` points at `https://localhost:7117/` (Debug builds).
- A Release build uses `Aperture\App.Release.config` instead (see `<AppConfig>` in `Aperture.csproj`).
- After publishing, put the site's HTTPS address in `App.Release.config` as `ApiBaseUrl`, ending in `/`. Then build the client in Release.

## 5. Check the hosted API

1. Open `https://<site>/ping` in a browser. It should answer `{"ok":true}`.
2. Time it from the laptop: `powershell -ExecutionPolicy Bypass -File audit\timings\Measure-Api.ps1 -Api https://<site>/`. It signs in to the hosted API as a demo user, so you run it yourself (Claude signs in only to an API on localhost).
3. The targets: `bi/summary` and Home each take 1.5 s or less from the client.
4. The answers come back gzip-compressed. Sign-in answers are not compressed, because they carry the token.

## Notes

- The API reads every date as the store's date (UTC+08:00, `StoreClock`), so the host's own clock and time zone don't matter. The database server runs on UTC+01:00.
- One API serves every store. Each request finds its store's database through master, so adding a store needs no new site.
