using System.Text.Json.Serialization;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Aperture.Api.Auth;
using Aperture.Api.Diagnostics;
using Aperture.Api.Services;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Repositories;
using Aperture.Infrastructure.Security;
using Aperture.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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
builder.Services.AddScoped<IStoreListRepository, StoreListRepository>();
builder.Services.AddScoped<ISettingsRepository, SettingsRepository>();
builder.Services.AddScoped<IBranchRepository, BranchRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IInteractionRepository, InteractionRepository>();
builder.Services.AddScoped<IFollowUpRepository, FollowUpRepository>();
builder.Services.AddScoped<IHomeRepository, HomeRepository>();
builder.Services.AddScoped<ISalesRepository, SalesRepository>();
builder.Services.AddScoped<IStockRepository, StockRepository>();
builder.Services.AddScoped<ISyncRepository, SyncRepository>();
builder.Services.AddScoped<IBiRepository, BiRepository>();
builder.Services.AddScoped<IRiskRepository, RiskRepository>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IRetentionRepository, RetentionRepository>();
builder.Services.AddScoped<IRetentionRuleRepository, RetentionRuleRepository>();
builder.Services.AddScoped<IRetentionAutomationRepository, RetentionAutomationRepository>();
builder.Services.AddScoped<IEmailRepository, EmailRepository>();
builder.Services.AddScoped<IMessagingRepository, MessagingRepository>();
builder.Services.AddScoped<ITenantStatusRepository, TenantStatusRepository>();
builder.Services.AddScoped<IMasterTenantRepository, MasterTenantRepository>();
builder.Services.AddScoped<IMasterDashboardRepository, MasterDashboardRepository>();
builder.Services.AddScoped<IOnboardingRepository, OnboardingRepository>();
builder.Services.AddScoped<TenantStatusActionFilter>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<HomeService>();
builder.Services.AddScoped<FollowUpService>();
builder.Services.AddScoped<BiService>();
builder.Services.AddScoped<BranchService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<SalesService>();
builder.Services.AddScoped<InteractionService>();
builder.Services.AddScoped<StockService>();
builder.Services.AddScoped<RetentionService>();
builder.Services.AddScoped<RetentionRuleService>();
builder.Services.AddScoped<RetentionAutomationService>();
builder.Services.AddHostedService<Aperture.Api.BackgroundServices.RetentionAutomationBackgroundService>();
builder.Services.AddScoped<RiskService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<SettingsService>();
builder.Services.AddScoped<StoreListService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<MessagingService>();
builder.Services.AddHostedService<NotificationBackgroundService>();
builder.Services.AddScoped<SyncService>();
builder.Services.AddScoped<MasterTenantService>();
builder.Services.AddScoped<MasterDashboardService>();
builder.Services.AddScoped<OnboardingService>();

// ---------- Retention emails (phase 8, D7): options, the server key, Gmail ----------
var emailOptions = Aperture.Api.Services.Email.EmailOptions.From(builder.Configuration);
if (emailOptions.UseFakeGmail && !builder.Environment.IsDevelopment())
    throw new InvalidOperationException("Email:UseFakeGmail is for the check scripts on the laptop only.");
builder.Services.AddSingleton(emailOptions);
builder.Services.AddSingleton<Aperture.Api.Services.Email.ServerKey>();
if (emailOptions.UseFakeGmail)
    builder.Services.AddSingleton<Aperture.Api.Services.Email.IGmailClient, Aperture.Api.Services.Email.FakeGmailClient>();
else
{
    builder.Services.AddHttpClient(Aperture.Api.Services.Email.GmailClient.HttpClientName);
    builder.Services.AddSingleton<Aperture.Api.Services.Email.IGmailClient, Aperture.Api.Services.Email.GmailClient>();
}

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

builder.Services.AddControllers(o =>
    {
        // Keep Minimal API validation behavior: services perform friendly field validation and return ProblemDetails with errors.
        o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    })
    .ConfigureApiBehaviorOptions(o =>
    {
        // Match Minimal API's bare 400 on query/route/JSON binding failures (e.g. GET /tenant/customers?page=abc).
        o.InvalidModelStateResponseFactory = _ => new StatusCodeResult(StatusCodes.Status400BadRequest);
    });

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);

builder.Services.AddProblemDetails();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        ctx.HttpContext.Response.ContentType = "application/problem+json";
        await ctx.HttpContext.Response.WriteAsJsonAsync(new
        {
            type = "https://tools.ietf.org/html/rfc6585#section-4",
            title = "Too Many Requests",
            status = 429,
            detail = "Too many requests from this address. Please wait a minute and try again."
        }, ct);
    };
    var isDev = builder.Environment.IsDevelopment();
    options.AddPolicy("auth", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = isDev ? 600 : 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });
    options.AddPolicy("unsubscribe", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = isDev ? 600 : 60,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });
});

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

// Global RFC 7807 ProblemDetails 500 handler (no stack trace outside Development). Placed before
// RequestTimingMiddleware so client-cancelled requests still terminate quietly as 499 without rethrowing.
app.UseExceptionHandler();
app.UseMiddleware<RequestTimingMiddleware>();
app.UseWhen(c => !c.Request.Path.StartsWithSegments("/auth"), a => a.UseResponseCompression());   // PERF-08 (BREACH: not next to a token)
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TermsAcceptanceMiddleware>();

app.MapControllers();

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
var seedUsers = app.Configuration.GetSection("SeedUsers").Get<List<SeedUser>>() ?? new();
await IdentitySeeder.SeedAsync(app.Services, seedUsers, app.Logger);
_ = TenantWarmUp.AtStartAsync(app.Services);   // PERF-06: open the pools of the stores in use
await app.WaitForShutdownAsync();
