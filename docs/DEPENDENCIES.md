# Dependencies and NuGet Inventory

This document catalogs every direct NuGet package referenced by the four projects in `Aperture CRM.slnx`, along with its exact version, verified license (read from each package's `.nuspec` / `LICENSE.txt`), the role it plays in the codebase, and the alternative that was evaluated.

> **Security & vulnerability audit (2026-12-16):** `dotnet list <project> package --vulnerable --include-transitive` reported **0 known vulnerabilities** across all four product projects and all backend check harnesses (`SecretProtectorCheck`, `GmailSdkCheck`). Full output is saved in [`docs/final/p8/packages-after-p8.txt`](final/p8/packages-after-p8.txt).

---

## 1. `Aperture.domain` (`net10.0`)

**Direct NuGet packages:** **None (0).**

- **Why:** Architectural rule enforced by `tools/checks/Check-Layers.ps1` (Rule 1). Keeping the Domain / Model project free of ORM, web, and third-party NuGet dependencies ensures entities, domain rules, metric catalogs, and DTOs remain pure C# and portable across layers (Microsoft Learn, *.NET Application Architecture Guide — Common web application architectures*).
- **Alternative considered:** Adding `System.ComponentModel.Annotations` or `FluentValidation` directly to `Aperture.domain`. Rejected because data annotations are already part of the .NET 10 BCL (`net10.0`), and keeping validation/ORM attributes out of the domain preserves zero-dependency purity.

---

## 2. `Aperture.infrastructure` (`net10.0`)

Owns EF Core `DbContext` definitions (`MasterCrmDbContext`, `TenantCrmDbContext`), migrations, repositories, SQL Server views/stored procedures, and `SecretProtector` (AES-256-GCM).

| Package | Version | License | Why it is used | Alternative considered |
|---|---|---|---|---|
| `Microsoft.EntityFrameworkCore.SqlServer` | `10.0.14` | MIT | Official EF Core database provider for SQL Server (MonsterASP + LocalDB): migrations, LINQ queries, parameter binding, and connection resiliency. | Dapper + hand-written `SqlConnection` / `DbUp`. Rejected because EF Core gives strongly typed schema migrations across 1 Master + N Tenant databases while still allowing raw SQL views/procs where appropriate. |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | `10.0.16` | MIT | Official ASP.NET Core Identity EF Core store (`IdentityUser`, `IdentityRole`, PBKDF2 password hashing, lockout) persisted in `MasterCrm`. | Custom password hashing (`Rfc2898DeriveBytes`) and custom user/role tables. Rejected because ASP.NET Core Identity follows OWASP password storage & lockout guidance out of the box. |
| `Microsoft.EntityFrameworkCore.Design` | `10.0.14` | MIT | Design-time migration scaffolding (`dotnet ef migrations add` / `script`). Marked `PrivateAssets="all"` so it is never shipped at runtime. | Hand-authored `.sql` migration scripts only. Kept EF Core design-time tooling so schema changes stay tracked in C# migrations and `Up`/`Down` pairs. |
| `Microsoft.EntityFrameworkCore.Tools` | `10.0.14` | MIT | Package Manager Console support (`Add-Migration`, `Update-Database`) inside Visual Studio alongside the `dotnet-ef` CLI. Marked `PrivateAssets="all"`. | `dotnet-ef` CLI only. Kept as a dev-only `PrivateAssets="all"` convenience for Visual Studio users with zero runtime footprint. |
| `System.Security.Cryptography.Pkcs` | `10.0.14` | MIT | Explicit security pin overriding a vulnerable transitive `9.0.11` version pulled in by `Microsoft.Data.SqlClient`. | Leaving the transitive default unpinned. Rejected because `dotnet list package --vulnerable --include-transitive` flagged `9.0.11`; pinning `10.0.14` eliminates the vulnerability cleanly. |

---

## 3. `Aperture.api` (`net10.0`)

Owns ASP.NET Core MVC controllers, business services, JWT auth, OpenAPI/Swagger, PDF/chart report generation, and Gmail OAuth 2.0 + email sending.

| Package | Version | License | Why it is used | Alternative considered |
|---|---|---|---|---|
| `Google.Apis.Auth` | `1.80.0` | Apache-2.0 | Official Google OAuth 2.0 client library for .NET (`PkceGoogleAuthorizationCodeFlow`, `GoogleAuthorizationCodeRequestUrl`, `GoogleCredential`, `TokenResponseException`). Replaces hand-written OAuth HTTP form posts in `Services/Email/GmailClient.cs` while keeping PKCE (`S256`), loopback redirect, encrypted refresh-token storage, and `gmail.send` least-privilege scope unchanged. | Hand-written `HttpClient` calls to `oauth2.googleapis.com` (previous implementation). Replaced in P8 (Professor's Note 5) so token serialization, endpoint constants (`GoogleAuthConsts`), structured `TokenResponseException` parsing, and retry policies come from Google's maintained SDK. |
| `Google.Apis.Gmail.v1` | `1.79.0.4352` | Apache-2.0 | Official Google Gmail v1 REST SDK (`GmailService`, `Users.Messages.Send`, `Message`, `GmailService.Scope.GmailSend`, `GoogleApiException`). Replaces hand-written JSON POSTs to `gmail.googleapis.com` in `Services/Email/GmailClient.cs`. Verified offline via `tools/checks/Check-GmailSdk.ps1` with a fake `HttpMessageHandler` (19/19 PASS, 0 emails sent). | Hand-written `HttpClient` JSON POST or SMTP (`MailKit`). Hand-written REST lacked typed request/error models; SMTP requires broader account access (`mail.google.com` or app passwords) instead of least-privilege `gmail.send` OAuth scope. |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | `10.0.14` | MIT | Official ASP.NET Core middleware for stateless JWT bearer token validation (issuer, audience, signing key, lifetime, role claims). | Cookie authentication or custom token middleware. Rejected because the desktop WinForms client (`Aperture`) authenticates over HTTP APIs with Bearer tokens rather than browser cookies. |
| `Microsoft.AspNetCore.OpenApi` | `10.0.13` | MIT | Built-in .NET 10 OpenAPI document generator (`/openapi/v1.json`) from ASP.NET Core controllers and endpoint metadata. | `Swashbuckle.AspNetCore.SwaggerGen`. Chosen because `Microsoft.AspNetCore.OpenApi` is Microsoft's first-party OpenAPI generator for .NET 9/10. |
| `Swashbuckle.AspNetCore.SwaggerUI` | `11.0.1` | MIT | Serves the interactive Swagger UI in Development pointed at `/openapi/v1.json` for manual API inspection and defense demos. | `Scalar.AspNetCore` or Redoc. Swagger UI is universally familiar to graders and requires minimal configuration. |
| `Microsoft.EntityFrameworkCore.Design` | `10.0.14` | MIT | Required on the startup project (`Aperture.api`) so `dotnet ef --startup-project Aperture.api` can resolve `IDesignTimeDbContextFactory` / DI services during migrations. Marked `PrivateAssets="all"`. | Separate migrations runner console project. Keeping `Design` as `PrivateAssets="all"` on `Aperture.api` is the standard EF Core CLI workflow. |
| `Microsoft.Bcl.Cryptography` | `10.0.16` | MIT | Explicit security pin overriding vulnerable transitive version `10.0.2` (`GHSA-jhxf-6qff-p2jg`) pulled in by cryptographic dependencies. | Leaving transitive `10.0.2` unpinned. Rejected to keep transitive vulnerability audit at 0. |
| `PDFsharp-MigraDoc` | `6.2.4` | MIT | Generates the server-side Sales & Inventory and Business Intelligence PDF reports (`Reports/`), including the P7 "Data sources and definitions" section built from `MetricCatalog`. | QuestPDF (community/commercial dual license) or headless Chrome/Playwright PDF printing. MigraDoc is MIT-licensed, pure .NET with no Chromium binary dependency, and runs cleanly on shared MonsterASP Windows hosting. |
| `ScottPlot` | `5.0.47` | MIT | Renders the six BI charts as PNG images embedded in server-side PDF reports via the shared `Shared/BiChartKit.cs` helper so dashboard charts and PDF charts match identically. | `System.Windows.Forms.DataVisualization` (Windows-only, not on .NET 10 Linux/server) or `OxyPlot`. ScottPlot 5 is actively maintained, MIT-licensed, and shares the exact API with `ScottPlot.WinForms` on the client. |

---

## 4. `Aperture` — WinForms Desktop Client (`net472`)

> **Lane note:** `Aperture\Aperture.csproj` is owned by the frontend/client lane and was not modified in P8. Its packages are documented here for full-solution completeness.

| Package | Version | License | Why it is used | Alternative considered |
|---|---|---|---|---|
| `Microsoft.Data.Sqlite` | `8.0.34` | MIT | Local SQLite cache (`OfflineStore`) enabling offline/resilient reads and fast startup caching on the WinForms desktop app, paired with `IncludeSqliteWin64Native` for AnyCPU 64-bit `e_sqlite3.dll` loading. *(Note: flagged in P1 as `P1-02` / Major — the 8.x line reached .NET 8 EOL on 2026-11-10; upgrade evaluation logged in `docs/final/FRONTEND.md`.)* | `System.Data.SQLite` (older native wrapper) or JSON file cache. `Microsoft.Data.Sqlite` is Microsoft's modern ADO.NET provider for SQLite with parameterized SQL and lightweight native packaging. |
| `Newtonsoft.Json` | `13.0.4` | MIT | JSON serialization/deserialization for API DTOs on `.NET Framework 4.7.2` where `System.Text.Json` is not built into the BCL. | `System.Text.Json` NuGet package on `net472`. `Newtonsoft.Json` has zero additional BCL polyfill chains on `.NET Framework 4.7.2` and handles legacy WinForms DTO conventions cleanly. |
| `Microsoft.Web.WebView2` | `1.0.4370.26` | BSD-3-Clause | Hosts modern HTML/CSS rich email preview and embedded web content inside WinForms without using the deprecated IE-based `WebBrowser` control. | WinForms `WebBrowser` (IE11/Trident, deprecated and insecure) or `CefSharp` (~150 MB Chromium bundle). WebView2 leverages Windows' built-in Edge Evergreen runtime with minimal installer size. |
| `ScottPlot.WinForms` | `5.0.47` | MIT | Interactive WinForms chart controls for the six BI dashboard graphs, sharing styling and data bindings with `Aperture.api` through `Shared/BiChartKit.cs`. | `System.Windows.Forms.DataVisualization` (dated styling, no server parity with .NET 10). Matching `ScottPlot` `5.0.47` across API and WinForms guarantees visual parity between screen and PDF. |

---

## 5. Non-NuGet Bundled Assets

- **Fonts (`Aperture.api/Fonts/` and `Aperture/Fonts/`):** `Inter`, `Instrument Sans`, and `JetBrains Mono` — all licensed under **SIL Open Font License 1.1 (OFL-1.1)**, with license text files bundled in output/publish directories so PDF rendering does not depend on host OS fonts.
- **Check harnesses (`tools/checks/SecretProtectorCheck`, `tools/checks/GmailSdkCheck`, `tools/checks/EvidenceHarness`):** Reference only the product projects (`Aperture.infrastructure` / `Aperture.api`) with **0 additional NuGet packages**.

---

## 6. External API Standard (Professor's Note 5) and Deferred Proposals

- **Adopted in P8:** Official Google .NET SDKs (`Google.Apis.Auth` + `Google.Apis.Gmail.v1`) replace hand-written `HttpClient` OAuth/Gmail REST code in `Aperture.api/Services/Email/GmailClient.cs`, following Google's official .NET API client guidance and Microsoft Learn's recommendation to prefer vendor-maintained SDKs for protocol/auth correctness.
- **Deferred proposals (see `docs/final/DEBATE.md`):** Standard packages for HTTP resilience/retries (`Microsoft.Extensions.Http.Resilience` / `Polly`), declarative request validation (`FluentValidation`), and structured logging sinks (`Serilog`) are analyzed as pros/cons proposals in `docs/final/DEBATE.md` rather than added during this stabilization round.
