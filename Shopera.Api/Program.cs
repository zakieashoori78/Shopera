
using System.Text;
using System.Text.Json;
using System.Net;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using System.Threading.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Shopera.Application;
using Shopera.Infrastructure;
using Shopera.Api.ExceptionHandling;
using Shopera.Api.CrossCutting;
using Shopera.Api.Observability;

var builder = WebApplication.CreateBuilder(args);

// Emit structured JSON logs in every environment.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
    options.UseUtcTimestamp = true;
});

// JSON serialization options for ProblemDetails responses.
var problemJsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

// Validate required configuration.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Missing configuration: ConnectionStrings:DefaultConnection.");
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
var jwtKey = builder.Configuration["Jwt:Key"];

if (string.IsNullOrWhiteSpace(jwtIssuer))
{
    throw new InvalidOperationException("Missing configuration: Jwt:Issuer.");
}

if (string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException("Missing configuration: Jwt:Audience.");
}

if (string.IsNullOrWhiteSpace(jwtKey) ||
    Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key must be configured and contain at least 32 UTF-8 bytes.");
}

// Validate CORS origins.
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

if (allowedOrigins.Length == 0 ||
    allowedOrigins.Any(origin =>
        string.IsNullOrWhiteSpace(origin) ||
        origin == "*" ||
        !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
        (uri.Scheme != Uri.UriSchemeHttp &&
         uri.Scheme != Uri.UriSchemeHttps) ||
        (!builder.Environment.IsDevelopment() &&
         uri.Scheme != Uri.UriSchemeHttps)))
{
    throw new InvalidOperationException(
        "Configure Cors:AllowedOrigins with explicit origins; Production origins must use HTTPS.");
}

// Validate allowed hosts in production.
var allowedHosts = builder.Configuration["AllowedHosts"];

if (!builder.Environment.IsDevelopment() &&
    (string.IsNullOrWhiteSpace(allowedHosts) ||
     allowedHosts.Trim() == "*"))
{
    throw new InvalidOperationException(
        "Production requires an explicit AllowedHosts value; wildcard hosts are not permitted.");
}

// Forwarded headers configuration.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto;

    var knownProxies = builder.Configuration
        .GetSection("ForwardedHeaders:KnownProxies")
        .Get<string[]>() ?? [];

    foreach (var proxy in knownProxies)
    {
        if (!IPAddress.TryParse(proxy, out var address))
        {
            throw new InvalidOperationException(
                $"ForwardedHeaders:KnownProxies contains an invalid IP address: '{proxy}'.");
        }

        options.KnownProxies.Add(address);
    }
});

// Register application and infrastructure dependencies.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString, builder.Configuration);

// JWT Authentication.
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),

            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();

// CORS.
builder.Services.AddCors(options =>
{
    options.AddPolicy("NextPolicy", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Exception handling and API validation.
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddScoped<FluentValidationActionFilter>();

builder.Services
    .AddControllers(options =>
        options.Filters.AddService<FluentValidationActionFilter>())
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problem = new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "The request payload is invalid.",
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                Instance = context.HttpContext.Request.Path
            };

            problem.Extensions["traceId"] =
                context.HttpContext.TraceIdentifier;

            if (context.HttpContext.Request.Headers.TryGetValue(
                "X-Correlation-ID", out var correlationId))
            {
                problem.Extensions["correlationId"] =
                    correlationId.ToString();
            }

            return new BadRequestObjectResult(problem);
        };
    });

// Rate Limiting.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too many requests.",
            Detail = "The request limit has been reached. Please retry later.",
            Type = "https://httpstatuses.com/429",
            Instance = context.HttpContext.Request.Path
        };

        problem.Extensions["traceId"] =
            context.HttpContext.TraceIdentifier;

        context.HttpContext.Response.ContentType =
            "application/problem+json";

        await context.HttpContext.Response.WriteAsync(
            JsonSerializer.Serialize(problem, problemJsonOptions),
            cancellationToken);
    };

    options.AddPolicy("Authentication", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            GetClientPartitionKey(httpContext),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("CatalogRead", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            GetClientPartitionKey(httpContext),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 120,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("Checkout", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? GetClientPartitionKey(httpContext),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("AuthenticatedWrite", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.User.FindFirst(
                System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? GetClientPartitionKey(httpContext),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// Swagger.
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT Authorization header using the Bearer scheme."
    });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});

var app = builder.Build();

// Forwarded headers must run before HTTPS redirection.
app.UseForwardedHeaders();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<RequestMetricsMiddleware>();

// Security response headers.
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";

        context.Response.Headers["Referrer-Policy"] =
            "strict-origin-when-cross-origin";

        context.Response.Headers["Permissions-Policy"] =
            "camera=(), microphone=(), geolocation=()";

        if (context.Request.Path.StartsWithSegments("/api/auth"))
        {
            context.Response.Headers["Cache-Control"] = "no-store";
        }

        return Task.CompletedTask;
    });

    await next();
});

// Initialize infrastructure and seed Identity roles.
await app.Services.InitializeInfrastructureAsync();

// Swagger only in development.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Exception handling.
app.UseExceptionHandler();

// Standard HTTP status code responses.
app.UseStatusCodePages(async statusCodeContext =>
{
    var httpContext = statusCodeContext.HttpContext;
    var status = httpContext.Response.StatusCode;

    var problem = new ProblemDetails
    {
        Status = status,

        Title = status switch
        {
            StatusCodes.Status401Unauthorized =>
                "Authentication required.",

            StatusCodes.Status403Forbidden =>
                "Forbidden.",

            StatusCodes.Status404NotFound =>
                "Resource not found.",

            StatusCodes.Status405MethodNotAllowed =>
                "Method not allowed.",

            _ => "The request could not be completed."
        },

        Type = $"https://httpstatuses.com/{status}",
        Instance = httpContext.Request.Path
    };

    problem.Extensions["traceId"] =
        httpContext.TraceIdentifier;

    if (httpContext.Request.Headers.TryGetValue(
        "X-Correlation-ID", out var correlationId))
    {
        problem.Extensions["correlationId"] =
            correlationId.ToString();
    }

    httpContext.Response.ContentType =
        "application/problem+json";

    await httpContext.Response.WriteAsync(
        JsonSerializer.Serialize(problem, problemJsonOptions),
        httpContext.RequestAborted);
});

// Production security.
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();

// Middleware pipeline.
app.UseCors("NextPolicy");
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

// Health checks.
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

// Controllers.
app.MapControllers();

app.Run();

// Client IP partition key for rate limiting.
static string GetClientPartitionKey(HttpContext context) =>
    context.Connection.RemoteIpAddress?
        .MapToIPv4()
        .ToString() ?? "unknown-client";

// Expose entry point for integration tests.
public partial class Program { }
