using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Infrastructure;
using MentorMenteePlatform.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("certificate-verify", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Mentor Mentee Platform API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Paste the JWT from login (without the word Bearer)."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddInfrastructure(builder.Configuration);

var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException("JWT settings are not configured.");

if (string.IsNullOrWhiteSpace(jwtSettings.Key) || Encoding.UTF8.GetByteCount(jwtSettings.Key) < 32)
{
    var configurationHint = builder.Environment.IsDevelopment()
        ? " Configure Jwt:Key with User Secrets (see README): dotnet user-secrets set \"Jwt:Key\" \"<your-secret-at-least-32-bytes>\" --project MentorMenteePlatform.API"
        : " Set Jwt:Key via the Jwt__Key environment variable or your host's secret store.";
    throw new InvalidOperationException("Jwt:Key must be at least 32 bytes." + configurationHint);
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.NameIdentifier
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("QuizOnly", policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim(TokenPurposes.ClaimType, TokenPurposes.Quiz));

    options.AddPolicy("AccessOnly", policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim(TokenPurposes.ClaimType, TokenPurposes.Access));
});

var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
if (corsOrigins is null or { Length: 0 })
{
    throw new InvalidOperationException(
        "Cors:AllowedOrigins must include at least one origin (see appsettings.json).");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policy =>
    {
        policy.WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Mentor Mentee Platform API v1");
        options.RoutePrefix = "swagger";
    });
    await DbInitializer.SeedAsync(app.Services);
}

app.UseCors("AllowAngularApp");
if (IsHttpsEndpointConfigured(app.Configuration))
{
    app.UseHttpsRedirection();
}
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

static bool IsHttpsEndpointConfigured(IConfiguration configuration)
{
    static bool UrlListIncludesHttps(string? urls) =>
        !string.IsNullOrWhiteSpace(urls) &&
        urls.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(url => url.StartsWith("https://", StringComparison.OrdinalIgnoreCase));

    if (UrlListIncludesHttps(configuration["urls"]))
    {
        return true;
    }

    if (UrlListIncludesHttps(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
    {
        return true;
    }

    if (UrlListIncludesHttps(configuration["applicationUrl"]))
    {
        return true;
    }

    foreach (var endpoint in configuration.GetSection("Kestrel:Endpoints").GetChildren())
    {
        if (UrlListIncludesHttps(endpoint["Url"]))
        {
            return true;
        }
    }

    return false;
}

public partial class Program;