using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using AuthService.Infrastructure.Identity;
using AuthService.Infrastructure.Persistence;
using AuthService.Application.Interfaces;
using Serilog;
using AuthService.Common.Logging;
using AuthService.Infrastructure.Services;
using AuthService.API.Extensions;
using AuthService.Common.Settings;
using AuthService.Infrastructure.Repositories;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Configurações da aplicação e variáveis de ambiente
builder.Configuration
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
    .AddEnvironmentVariables();

// PostgreSQL
var dbHost = builder.Configuration["DB_HOST"];
var dbPort = builder.Configuration["DB_PORT"];
var dbName = builder.Configuration["DB_NAME"];
var dbUser = builder.Configuration["DB_USER"];
var dbPassword = builder.Configuration["DB_PASSWORD"];
var connectionString = $"Host={dbHost};Port={dbPort};Database={dbName};Username={dbUser};Password={dbPassword}";

builder.Services.AddDbContext<AuthDbContext>(options =>
    options.UseNpgsql(connectionString));

// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<AuthDbContext>()
.AddDefaultTokenProviders();

// Redis
var redisConn = builder.Configuration["REDIS_CONNECTION_STRING"];
Console.WriteLine($"Redis connection string: {redisConn}");

if (string.IsNullOrWhiteSpace(redisConn))
    throw new Exception("REDIS_CONNECTION_STRING não foi definida.");

builder.Services.AddStackExchangeRedisCache(options =>
{
    var redisUri = new Uri(redisConn);
    var config = new ConfigurationOptions
    {
        EndPoints = { { redisUri.Host, redisUri.Port } },
        Ssl = true,
        AbortOnConnectFail = false,
        Password = redisUri.UserInfo.Split(':')[1]
    };

    options.ConfigurationOptions = config;
});


// Injeção de dependências
builder.Services.AddScoped<IAuthService, AuthService.Infrastructure.Services.AuthService>();
builder.Services.AddScoped<ILoginAttemptService, LoginAttemptService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddSingleton(typeof(ILogHelper<>), typeof(LogHelper<>));
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<ILoginAuditService, LoginAuditService>();
builder.Services.AddScoped<ILoginAuditService, LoginAuditService>();
builder.Services.AddScoped<ILoginAuditRepository, LoginAuditRepository>();
builder.Services.AddScoped<ILoginAuditService, LoginAuditService>();

builder.Services.AddControllers();
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpContextAccessor();

// CORS
var allowedOrigins = builder.Configuration["CORS__ALLOWED_ORIGINS"]?
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        if (allowedOrigins != null && allowedOrigins.Any())
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        }
        else
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
    });

    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Serilog
Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("Logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();


builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>();

    if (string.IsNullOrWhiteSpace(jwtSettings?.Key))
        throw new Exception("Jwt:Key não foi definida. Verifique se a variável JWT__KEY está configurada no ambiente.");

    var jwtKey = Encoding.ASCII.GetBytes(jwtSettings.Key);
    Console.WriteLine($"JWT Key: OK ({jwtKey.Length} caracteres)");


    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(jwtKey),
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true
    };
});

builder.WebHost.UseUrls("http://0.0.0.0:5000");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCustomExceptionHandler();
app.UseHttpsRedirection();
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();
app.UseRequestId();
app.UseRequestLogging();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

    var retryCount = 0;
    var maxRetries = 5;

    while (retryCount < maxRetries)
    {
        try
        {
            db.Database.Migrate();
            break; 
        }
        catch (Exception ex)
        {
            retryCount++;
            Console.WriteLine($"Tentativa {retryCount} de aplicar migrations falhou. Erro: {ex.Message}");

            if (retryCount == maxRetries)
                throw;

            Thread.Sleep(3000);
        }
    }
}

app.Run();
