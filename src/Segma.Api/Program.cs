using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Segma.Api.Identity;
using Segma.Api.Infrastructure;
using Segma.Common.Infrastructure;
using Segma.Common.Infrastructure.Http;
using Segma.Modules.Directory;
using Segma.Modules.Engagement;
using Segma.Modules.Engagement.Endpoints;
using Segma.SharedKernel;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// ── Logging (standards §10: structured, centralised, correlation id) ─────────
builder.Host.UseSerilog((ctx, sp, log) => log
    .ReadFrom.Configuration(ctx.Configuration)
    .ReadFrom.Services(sp)
    .Enrich.FromLogContext());

// ── Core services ────────────────────────────────────────────────────────────
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddCommonInfrastructure(config);
builder.Services.AddDirectoryModule(config);
builder.Services.AddEngagementModule(config);

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    o.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip;
});

builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
    ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// ── Admin identity (internal team only) ──────────────────────────────────────
builder.Services.AddDbContext<AdminDbContext>(o => o
    .UseSqlServer(config.GetConnectionString("Segma"), sql => sql.MigrationsHistoryTable("__ef_migrations", AdminDbContext.Schema))
    .UseSnakeCaseNamingConvention());
builder.Services.AddOptions<AdminSeedOptions>().Bind(config.GetSection(AdminSeedOptions.Section));
builder.Services.AddSingleton<AdminSeeder>();

builder.Services
    .AddIdentityApiEndpoints<AdminUser>(o =>
    {
        // Standards §9.1: ≥12 chars, lockout after 5 failures.
        o.Password.RequiredLength = 12;
        o.Password.RequireNonAlphanumeric = false;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        o.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<AdminDbContext>();

var requireMfa = config.GetValue($"{AdminSeedOptions.Section}:RequireMfa", true);
builder.Services.AddAuthorizationBuilder()
    // Closed by default (standards §9.1): public endpoints opt out with AllowAnonymous.
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(WaitlistEndpoints.AdminPolicy, p =>
    {
        p.RequireRole(Roles.SuperAdmin, Roles.Editor);
        if (requireMfa) p.RequireClaim("amr", "mfa");
    });

// ── CORS: only segma-web origins (standards §9.2) ───────────────────────────
var allowedOrigins = config.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(allowedOrigins)
    .WithMethods("GET", "POST")
    .WithHeaders("Content-Type", "Accept", "Accept-Language", "Authorization")));

// ── Rate limiting: strict on public forms (standards §9.2) ───────────────────
var joinPerMinute = config.GetValue("RateLimits:WaitlistJoinPerMinute", 5);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    static string Ip(HttpContext h) => h.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    o.AddPolicy(WaitlistEndpoints.JoinRateLimit, h => RateLimitPartition.GetFixedWindowLimiter(Ip(h),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = joinPerMinute, Window = TimeSpan.FromMinutes(1) }));
    o.AddPolicy(WaitlistEndpoints.ConfirmRateLimit, h => RateLimitPartition.GetFixedWindowLimiter(Ip(h),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(h => RateLimitPartition.GetFixedWindowLimiter(Ip(h),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 300, Window = TimeSpan.FromMinutes(1) }));
});

// Behind a reverse proxy: trust X-Forwarded-For ONLY from the proxies listed in config,
// otherwise any client could spoof its IP and bypass the rate limits.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    foreach (var ip in config.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
        o.KnownProxies.Add(System.Net.IPAddress.Parse(ip));
});

builder.Services.AddHealthChecks()
    .AddSqlServer(config.GetConnectionString("Segma")!, name: "sqlserver", tags: ["ready"]);

builder.Services.AddOpenApi();

var app = builder.Build();

// ── Startup guards: refuse unsafe production config ──────────────────────────
if (app.Environment.IsProduction())
{
    if (string.IsNullOrEmpty(config["Turnstile:SecretKey"]))
        throw new InvalidOperationException("Turnstile:SecretKey is required in Production.");
    if (!string.Equals(config["Email:Provider"], "Smtp", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Email:Provider must be Smtp in Production.");
}

// ── Pipeline ────────────────────────────────────────────────────────────────
app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseSerilogRequestLogging();
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h.XContentTypeOptions = "nosniff";
    h["Referrer-Policy"] = "no-referrer";
    h.XFrameOptions = "DENY";
    h.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
    await next();
});
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    // OpenAPI is closed outside Development (standards §4).
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.MapHealthChecks("/health/live", new() { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new() { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();

var v1 = app.MapGroup("/api/v1");
v1.MapWaitlistEndpoints();

// Admin login (bearer tokens, 2FA supported). Public self-registration is disabled.
v1.MapGroup("/auth")
    .WithTags("Admin · Auth")
    .AddEndpointFilter(async (ctx, next) =>
        ctx.HttpContext.Request.Path.Value?.EndsWith("/register", StringComparison.OrdinalIgnoreCase) == true
            ? Results.NotFound()
            : await next(ctx))
    .RequireRateLimiting(WaitlistEndpoints.JoinRateLimit)
    .MapIdentityApi<AdminUser>()
    // Login/refresh/2FA-challenge must be reachable without a token; /manage/* keeps its own RequireAuthorization.
    .Add(endpoint =>
    {
        if (endpoint is RouteEndpointBuilder r && r.RoutePattern.RawText?.Contains("/manage", StringComparison.OrdinalIgnoreCase) != true)
            endpoint.Metadata.Add(new AllowAnonymousAttribute());
    });

await app.Services.GetRequiredService<AdminSeeder>().SeedAsync(CancellationToken.None);

await app.RunAsync();

/// <summary>Entry point marker for WebApplicationFactory in integration tests.</summary>
public partial class Program;
