using System.Text.Json.Serialization;
using Aperture.Api.Auth;
using Aperture.Api.Diagnostics;
using Aperture.Api.Endpoints;
using Aperture.Api.Endpoints.Tenant;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Security;
using Aperture.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ---------- Request log (PERF-16): one line per request with its time and SQL statement count ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<SqlCommandCounter>();
builder.Services.AddSingleton<IInterceptor>(sp => sp.GetRequiredService<SqlCommandCounter>());   // TenantDbContextFactory adds these

// ---------- Databases ----------
builder.Services.AddDbContext<MasterCrmDbContext>((sp, options) =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("MasterCrm"),
        sql => sql.EnableRetryOnFailure(3))
    .AddInterceptors(sp.GetRequiredService<SqlCommandCounter>()));

builder.Services.AddDbContext<TenantCrmDbContext>((sp, options) =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("TenantCrm"))
    .AddInterceptors(sp.GetRequiredService<SqlCommandCounter>()));

// PERF-08: JSON answers go out gzip-compressed when the client asks (the WinForms client does); over HTTPS too, since the API is
// reached across the internet. Sign-in answers are left uncompressed (they carry the token; see app.UseWhen below).
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);
builder.Services.AddMemoryCache();   // PERF-04: tenant database locations and settings, keyed by company
builder.Services.AddScoped<ITenantDatabaseResolver, TenantDatabaseResolver>();
builder.Services.AddScoped<ITenantDbContextFactory, TenantDbContextFactory>();
builder.Services.AddScoped<Aperture.Api.Services.BiService>();   // bi/summary and the BI report (PERF-01)
builder.Services.AddScoped<Aperture.Api.Services.BranchService>();   // UC-08 branch management (Final Lab, LF-R1)
builder.Services.AddScoped<Aperture.Api.Services.CustomerService>();   // UC-03 customer profiles (Phase 8)
builder.Services.AddScoped<Aperture.Api.Services.SalesService>();   // UC-04 sales by receipt (Phase 8)
builder.Services.AddScoped<Aperture.Api.Services.InteractionService>();   // UC-02 inquiries, complaints, feedback (Phase 8)
builder.Services.AddScoped<Aperture.Api.Services.StockService>();   // UC-12 item availability & waitlist (Phase 8)
builder.Services.AddScoped<Aperture.Api.Services.RetentionService>();   // UC-07 retention actions (Phase 8)
builder.Services.AddScoped<Aperture.Api.Services.MasterTenantService>();   // UC-09 master tenants & subscriptions (LF-R4, LF-R6)
builder.Services.AddScoped<Aperture.Api.Services.MasterDashboardService>();   // UC-10 master BI (LF-R5)
builder.Services.AddScoped<Aperture.Api.Services.OnboardingService>();   // UC-09 Mode B onboarding (LF-R4, LF-R7)

// ---------- Retention emails (phase 8, D7): options, the server key, Gmail ----------
var emailOptions = Aperture.Api.Services.Email.EmailOptions.From(builder.Configuration);
if (emailOptions.UseFakeGmail && !builder.Environment.IsDevelopment())
    throw new InvalidOperationException("Email:UseFakeGmail is for the check scripts on the laptop only.");
builder.Services.AddSingleton(emailOptions);
builder.Services.AddSingleton<Aperture.Api.Services.Email.ServerKey>();
if (emailOptions.UseFakeGmail)
    builder.Services.AddSingleton<Aperture.Api.Services.Email.IGmailClient, Aperture.Api.Services.Email.FakeGmailClient>();
else
    builder.Services.AddHttpClient<Aperture.Api.Services.Email.IGmailClient, Aperture.Api.Services.Email.GmailClient>(h => h.Timeout = TimeSpan.FromSeconds(30));

// ---------- Identity (users, roles, PBKDF2 password hashes in the master database) ----------
builder.Services
    .AddIdentityCore<ApplicationUser>(o =>
    {
        o.Password.RequiredLength = 8;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        o.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyz0123456789-._@";
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<MasterCrmDbContext>();

// ---------- JWT ----------
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (jwt.Key.Length < 32) throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");
builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton<TokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwt.SigningKey(),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            RoleClaimType = System.Security.Claims.ClaimTypes.Role,
            NameClaimType = AppClaims.UserName
        };
    });

builder.Services.AddAuthorizationBuilder()
    // Every endpoint needs a valid token unless it says AllowAnonymous.
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(Policies.SuperAdmin, p => p.RequireRole(AppRoles.SuperAdmin))
    .AddPolicy(Policies.TenantUser, p => p
        .RequireClaim(AppClaims.CompanyId)
        .RequireRole(AppRoles.TenantRoles))
    .AddPolicy(Policies.ManagerOrAdmin, p => p
        .RequireClaim(AppClaims.CompanyId)
        .RequireRole(AppRoles.Manager, AppRoles.AdminClient))
    .AddPolicy(Policies.AdminClient, p => p
        .RequireClaim(AppClaims.CompanyId)
        .RequireRole(AppRoles.AdminClient));

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);

builder.Services.AddOpenApi(o => o.AddDocumentTransformer<BearerSecurityTransformer>());

var app = builder.Build();

// One-time CLI mode (Phase 6, SEC-06 / LF-R7): encrypts TenantCredentials:{key} from config/user-secrets into MasterCrm.
// Prints company IDs, keys, and SQL user IDs only; never prints any password or key material.
if (args.Any(a => a.Equals("protect-tenant-credentials", StringComparison.OrdinalIgnoreCase)))
{
    using var scope = app.Services.CreateScope();
    var masterDb = scope.ServiceProvider.GetRequiredService<MasterCrmDbContext>();
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var protector = SecretProtector.FromBase64(config[SecretProtector.ConfigKey]);
    if (protector == null)
    {
        Console.Error.WriteLine($"ERROR: {SecretProtector.ConfigKey} is missing or not a valid 32-byte Base64 key.");
        Environment.ExitCode = 1;
        return;
    }

    var rows = await masterDb.CompanyDatabases
        .Where(d => d.IsActive && d.CredentialKey != "")
        .OrderBy(d => d.CompanyDatabaseId)
        .ToListAsync();

    var updated = 0;
    foreach (var row in rows)
    {
        var userId = config[$"TenantCredentials:{row.CredentialKey}:UserId"];
        var password = config[$"TenantCredentials:{row.CredentialKey}:Password"];
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(password))
        {
            Console.WriteLine($"SKIP  CompanyId={row.CompanyId} DbId={row.CompanyDatabaseId} Key={row.CredentialKey} (no config credentials)");
            continue;
        }
        row.SqlUserId = userId.Trim();
        row.SqlPasswordEnc = protector.Protect(password);
        updated++;
        Console.WriteLine($"OK    CompanyId={row.CompanyId} DbId={row.CompanyDatabaseId} Key={row.CredentialKey} SqlUserId={row.SqlUserId} (encrypted)");
    }
    if (updated > 0) await masterDb.SaveChangesAsync();
    Console.WriteLine($"Protected {updated} tenant database credential(s) in MasterCrm.");
    return;
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    // Swagger UI at /swagger, reading the document above. Authorize with the token from POST /auth/login.
    app.UseSwaggerUI(o =>
    {
        o.SwaggerEndpoint("/openapi/v1.json", "Aperture CRM API");
        o.DocumentTitle = "Aperture CRM API";
        o.EnablePersistAuthorization();
    });
}

app.UseMiddleware<RequestTimingMiddleware>();
app.UseWhen(c => !c.Request.Path.StartsWithSegments("/auth"), a => a.UseResponseCompression());   // PERF-08 (BREACH: not next to a token)
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

// Revisions R1: the client's "is the API back?" check while offline. Anonymous, no data.
app.MapGet("/ping", () => Results.Ok(new { ok = true })).AllowAnonymous();
app.MapAuthEndpoints();
app.MapFoundationEndpoints();
app.MapMasterEndpoints();
app.MapTenantEndpoints();
Aperture.Api.Endpoints.Tenant.EmailEndpoints.MapUnsubscribe(app);   // phase 8: the public unsubscribe page

// R0 (MVC/DB revision): prints every registered route (method, normalized pattern, policy/anonymous) with no DB call.
if (args.Any(a => a.Equals("list-routes", StringComparison.OrdinalIgnoreCase)))
{
    var lines = new List<string>();
    foreach (var ds in ((IEndpointRouteBuilder)app).DataSources)
    {
        foreach (var ep in ds.Endpoints.OfType<RouteEndpoint>())
        {
            var pattern = (ep.RoutePattern.RawText ?? "").Trim('/');
            var methods = ep.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods;
            if (methods == null || methods.Count == 0) continue;

            string policy;
            if (ep.Metadata.GetMetadata<IAllowAnonymous>() != null)
            {
                policy = "anonymous";
            }
            else
            {
                var policies = ep.Metadata.GetOrderedMetadata<IAuthorizeData>()
                    .Select(a => a.Policy)
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(p => p, StringComparer.Ordinal)
                    .ToList();
                policy = policies.Count > 0 ? string.Join("+", policies) : "authenticated";
            }

            foreach (var method in methods)
            {
                lines.Add($"{method.ToUpperInvariant()} {pattern} {policy}");
            }
        }
    }

    foreach (var line in lines.Distinct(StringComparer.Ordinal).OrderBy(l => l, StringComparer.Ordinal))
    {
        Console.WriteLine(line);
    }
    return;
}

// PERF-18: listen first, then check the seed (one statement when there is nothing to do). The check also opens the first master
// connection before anyone signs in. A failure still stops the API, as before.
await app.StartAsync();
await IdentitySeeder.SeedAsync(app.Services, app.Configuration, app.Logger);
_ = Aperture.Api.Services.TenantWarmUp.AtStartAsync(app.Services);   // PERF-06: open the pools of the stores in use
await app.WaitForShutdownAsync();
