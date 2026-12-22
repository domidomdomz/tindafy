using System.Text;
using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text.Json;
using Tindafy.Api.Common.Audit;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Email;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Http;
using Tindafy.Api.Common.OpenApi;
using Tindafy.Api.Common.Fiscal;
using Tindafy.Api.Common.Payments;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Features.Audit;
using Tindafy.Api.Features.Auth;
using Tindafy.Api.Features.Customers;
using Tindafy.Api.Features.Demo;
using Tindafy.Api.Features.Tasks;
using Tindafy.Api.Features.Health;
using Tindafy.Api.Features.Loyalty;
using Tindafy.Api.Features.OrgSettings;
using Tindafy.Api.Features.Inventory;
using Tindafy.Api.Features.Pos;
using Tindafy.Api.Features.Products;
using Tindafy.Api.Features.PublicApi;
using Tindafy.Api.Features.Purchasing;
using Tindafy.Api.Features.Reports;
using Tindafy.Api.Features.Sales;
using Tindafy.Api.Features.Suppliers;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.Api.Persistence.Seeding;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, HttpTenantContext>();
builder.Services.AddScoped<IAuditWriter, EfAuditWriter>();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IPaymentProvider, ManualPaymentProvider>();
builder.Services.AddSingleton<IFiscalDocument, NoOpFiscalDocument>();
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.Configure<DemoOptions>(builder.Configuration.GetSection(DemoOptions.SectionName));
builder.Services.AddScoped<IEmailSender, RoutingEmailSender>();
builder.Services.AddScoped<DemoOrgSeeder>();

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection")));

builder.Services.AddIdentityCore<AppUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<AppDbContext>();

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(
        o => !string.IsNullOrWhiteSpace(o.Issuer)
             && !string.IsNullOrWhiteSpace(o.Audience)
             && o.SigningKey is { Length: >= 32 },
        "Jwt:Issuer, Jwt:Audience, and a Jwt:SigningKey of at least 32 characters are required.")
    .ValidateOnStart();

builder.Services.AddSingleton<JwtTokenService>();

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "uid",
            RoleClaimType = "role",
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (context.Request.Cookies.TryGetValue(JwtTokenService.AccessCookie, out var token)
                    && !string.IsNullOrWhiteSpace(token))
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                await ApiProblemJson.WriteAsync(
                    context.Response,
                    StatusCodes.Status401Unauthorized,
                    title: "Unauthorized",
                    detail: "Authentication is required for this Tindafy API endpoint.",
                    code: "auth.unauthenticated",
                    resolution:
                    "Sign in with POST /api/auth/login or POST /api/auth/demo-login so tindafy_access / tindafy_refresh cookies are set, then retry.",
                    instance: context.Request.Path.Value,
                    cancellationToken: context.HttpContext.RequestAborted);
            },
            OnForbidden = async context =>
            {
                await ApiProblemJson.WriteAsync(
                    context.Response,
                    StatusCodes.Status403Forbidden,
                    title: "Forbidden",
                    detail: "Your role or branch assignment cannot perform this action.",
                    code: "auth.forbidden",
                    resolution: "Use a role or branch that is allowed for this endpoint (see OpenAPI security and AuthPolicies).",
                    instance: context.Request.Path.Value,
                    cancellationToken: context.HttpContext.RequestAborted);
            },
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthPolicies.OwnerOnly, policy =>
        policy.RequireClaim("role", AuthPolicies.Owner));
    options.AddPolicy(AuthPolicies.ManagerAccess, policy =>
        policy.RequireClaim("role", AuthPolicies.Owner, AuthPolicies.Manager));
    options.AddPolicy(AuthPolicies.PosAccess, policy =>
        policy.RequireClaim("role", AuthPolicies.Owner, AuthPolicies.Manager, AuthPolicies.Cashier));
    options.AddPolicy(AuthPolicies.InventoryAccess, policy =>
        policy.RequireClaim("role", AuthPolicies.Owner, AuthPolicies.Manager, AuthPolicies.Inventory));
    options.AddPolicy(AuthPolicies.CrmAccess, policy =>
        policy.RequireClaim("role", AuthPolicies.Owner, AuthPolicies.Manager, AuthPolicies.Cashier));
    options.AddPolicy(AuthPolicies.ReportsAccess, policy =>
        policy.RequireClaim("role", AuthPolicies.Owner, AuthPolicies.Manager));
    options.AddPolicy(AuthPolicies.AnyMember, policy =>
        policy.RequireClaim("role", AuthPolicies.Owner, AuthPolicies.Manager, AuthPolicies.Cashier, AuthPolicies.Inventory));
});

builder.Services.AddValidatorsFromAssemblyContaining<RegisterOrgValidator>();
builder.Services.AddOpenApi(options => OpenApiAgenticEnrichment.Configure(options));

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        var response = context.HttpContext.Response;
        response.StatusCode = StatusCodes.Status429TooManyRequests;
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait)
            ? (int)Math.Ceiling(wait.TotalSeconds)
            : RateLimitHeadersMiddleware.DefaultWindowSeconds;
        response.Headers.RetryAfter = retryAfter.ToString(System.Globalization.CultureInfo.InvariantCulture);
        response.ContentType = "application/problem+json";
        var problem = new
        {
            type = "https://httpstatuses.com/429",
            title = "Too Many Requests",
            status = 429,
            detail = "Rate limit exceeded for this client.",
            code = "http.rate_limited",
            resolution = "Slow down and retry after the Retry-After / RateLimit window.",
        };
        await response.WriteAsync(JsonSerializer.Serialize(problem), token);
    };
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
    options.AddPolicy("sale-sync", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.User.FindFirst("org_id")?.Value
            ?? httpContext.Connection.RemoteIpAddress?.ToString()
            ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
    options.AddPolicy("demo-reset", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
            }));
});

var app = builder.Build();

app.UseCors();
app.UseMiddleware<RateLimitHeadersMiddleware>();
app.UseMiddleware<CsrfOriginMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseStatusCodePages(async statusCodeContext =>
{
    var http = statusCodeContext.HttpContext;
    if (!http.Request.Path.StartsWithSegments("/api") || http.Response.HasStarted)
    {
        return;
    }

    // Skip if a body was already written (ProblemDetails, JSON payloads, etc.).
    if (http.Response.ContentLength is > 0)
    {
        return;
    }

    var status = http.Response.StatusCode;
    if (status is < 400 or >= 600)
    {
        return;
    }

    var (title, code, detail, resolution) = status switch
    {
        StatusCodes.Status400BadRequest => (
            "Bad Request",
            "http.bad_request",
            "The request was invalid.",
            "Correct the request body or query parameters and retry. See /openapi.json."),
        StatusCodes.Status401Unauthorized => (
            "Unauthorized",
            "auth.unauthenticated",
            "Authentication is required for this Tindafy API endpoint.",
            "Sign in with POST /api/auth/login or POST /api/auth/demo-login, then retry."),
        StatusCodes.Status403Forbidden => (
            "Forbidden",
            "auth.forbidden",
            "Your role or branch assignment cannot perform this action.",
            "Use a role or branch that is allowed for this endpoint."),
        StatusCodes.Status404NotFound => (
            "Not Found",
            "route.not_found",
            $"No Tindafy API endpoint matches '{http.Request.Path}'.",
            "Inspect /openapi.json or start with GET /api/health."),
        StatusCodes.Status405MethodNotAllowed => (
            "Method Not Allowed",
            "http.method_not_allowed",
            $"HTTP {http.Request.Method} is not allowed for '{http.Request.Path}'.",
            "Use a method documented for this path in /openapi.json."),
        StatusCodes.Status429TooManyRequests => (
            "Too Many Requests",
            "http.rate_limited",
            "Rate limit exceeded for this client.",
            "Slow down and retry after the Retry-After / RateLimit window."),
        _ => (
            "Request failed",
            $"http.status_{status}",
            $"The Tindafy API returned HTTP {status}.",
            "See /openapi.json and /developers for expected request shapes."),
    };

    await ApiProblemJson.WriteAsync(
        http.Response,
        status,
        title,
        detail,
        code,
        resolution,
        instance: http.Request.Path.Value,
        cancellationToken: http.RequestAborted);
});

app.MapOpenApi();
app.MapHealthEndpoints();
app.MapAuthEndpoints();
app.MapDemoEndpoints();
app.MapPublicApiEndpoints();
app.MapOrgSettingsEndpoints();
app.MapBranchEndpoints();
app.MapUserEndpoints();
app.MapProductEndpoints();
app.MapInventoryEndpoints();
app.MapTransferEndpoints();
app.MapSupplierEndpoints();
app.MapCustomerEndpoints();
app.MapLoyaltyEndpoints();
app.MapTaskEndpoints();
app.MapPurchaseOrderEndpoints();
app.MapGoodsReceiptEndpoints();
app.MapSaleEndpoints();
app.MapPosSnapshotEndpoints();
app.MapReportEndpoints();
app.MapAuditEndpoints();

// Unmatched /api/* routes must return ProblemDetails JSON (not an empty 404) for agents.
app.MapFallback("/api/{**path}", (HttpRequest request) => ProblemDetailsExtensions.ApiRouteNotFound(request))
    .ExcludeFromDescription()
    .AllowAnonymous();

if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    if (configuration.GetValue("Database:MigrateOnStartup", false))
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    var demoOptions = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DemoOptions>>().Value;
    if (demoOptions.SeedOnStartup)
    {
        var seeder = scope.ServiceProvider.GetRequiredService<DemoOrgSeeder>();
        await seeder.EnsureSeededAsync();
    }
}

app.Run();

public partial class Program;

