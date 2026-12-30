using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using StudyPulse.Api.Hubs;
using StudyPulse.Api.Middleware;
using StudyPulse.Api.Services;
using StudyPulse.Application;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Modules.Rooms.Interfaces;
using StudyPulse.Infrastructure;
using StudyPulse.Infrastructure.Identity;
using StudyPulse.Infrastructure.Persistence;
using StudyPulse.Infrastructure.Persistence.Seed;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddOpenApi();
builder.Services.AddSignalR();
builder.Services.AddHealthChecks();

builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IStudyRoomRealtimeNotifier, SignalRStudyRoomNotifier>();

builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(
    builder.Configuration,
    registerBackgroundWorker: !builder.Environment.IsEnvironment("Testing"));

ConfigureJwtAuthentication(builder);
ConfigureCors(builder);

var app = builder.Build();

app.UseExceptionHandler();

app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "StudyPulse API v1");
    options.RoutePrefix = "swagger";
});

if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Ok(new
{
    service = "StudyPulse API",
    status = "Running",
    swagger = "/swagger",
    health = "/health"
}));
app.MapHealthChecks("/health");
app.MapControllers();
app.MapHub<StudyRoomHub>("/hubs/study-rooms");

await InitializeDatabaseAsync(app, app.Lifetime.ApplicationStopping);

app.Run();

static void ConfigureJwtAuthentication(WebApplicationBuilder builder)
{
    var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
    var signingKey = jwtSection["SigningKey"];

    if (string.IsNullOrWhiteSpace(signingKey) || signingKey.Length < 32)
    {
        if (!builder.Environment.IsEnvironment("Testing"))
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey yapılandırması eksik veya 32 karakterden kısa. User Secrets veya ortam değişkeni ile tanımlayın.");
        }
        builder.Services.AddAuthorization();
        return;
    }

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSection["Issuer"] ?? "StudyPulse.Api",
                ValidAudience = jwtSection["Audience"] ?? "StudyPulse.Web",
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                ClockSkew = TimeSpan.FromSeconds(30)
            };

            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    var path = context.HttpContext.Request.Path;
                    if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                    {
                        context.Token = accessToken;
                    }
                    return Task.CompletedTask;
                }
            };
        });

    builder.Services.AddAuthorization();
}

static void ConfigureCors(WebApplicationBuilder builder)
{
    var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    var csvOrigins = builder.Configuration["Cors:AllowedOriginsCsv"];
    if (!string.IsNullOrWhiteSpace(csvOrigins))
    {
        origins = origins
            .Concat(csvOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    if (origins.Length == 0)
    {
        origins = ["http://localhost:3000"];
    }

    origins = origins.Select(o => o.TrimEnd('/')).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("FrontendPolicy", policy =>
        {
            policy.WithOrigins(origins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        });
    });
}

static async Task InitializeDatabaseAsync(WebApplication app, CancellationToken cancellationToken)
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (dbContext.Database.IsRelational())
    {
        await dbContext.Database.MigrateAsync(cancellationToken);
    }
    else
    {
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);
    }

    var seeder = scope.ServiceProvider.GetRequiredService<StudyPulseSeeder>();
    await seeder.SeedAsync(cancellationToken);
}

public partial class Program;
