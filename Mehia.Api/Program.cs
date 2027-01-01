using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Mehia.Api.Middleware;
using Mehia.Api.Security;
using Mehia.Application.Services;
using Mehia.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("MehiaDatabase")
    ?? throw new InvalidOperationException("Falta la cadena de conexiÃ³n 'MehiaDatabase'.");

var jwtKey = builder.Configuration["Jwt:Key"];
var usesEphemeralJwtKey = false;
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("La clave 'Jwt:Key' debe tener al menos 32 caracteres en producciÃ³n.");
    }

    // Permite arrancar en Development con un repo reciÃ©n clonado (Jwt:Key vacÃ­a) sin
    // deshabilitar la autenticaciÃ³n. Los tokens se invalidan al reiniciar el proceso.
    jwtKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    usesEphemeralJwtKey = true;
}

var jwtSettings = new JwtSettings(
    jwtKey,
    builder.Configuration["Jwt:Issuer"] ?? "Mehia.Api",
    builder.Configuration["Jwt:Audience"] ?? "Mehia.Client",
    builder.Configuration.GetValue<int?>("Jwt:ExpirationMinutes") ?? 120);

var maxFailedAttempts = builder.Configuration.GetValue<int?>("Security:Login:MaxFailedAttempts") ?? 5;
var lockoutMinutes = builder.Configuration.GetValue<int?>("Security:Login:LockoutMinutes") ?? 15;
var refreshTokenDays = builder.Configuration.GetValue<int?>("Security:Login:RefreshTokenDays") ?? 7;
var loginPermitLimit = builder.Configuration.GetValue<int?>("Security:Login:LoginPermitLimit") ?? 10;
var loginWindowSeconds = builder.Configuration.GetValue<int?>("Security:Login:LoginWindowSeconds") ?? 60;

var loginSecuritySettings = new LoginSecuritySettings(
    maxFailedAttempts,
    TimeSpan.FromMinutes(lockoutMinutes),
    TimeSpan.FromDays(refreshTokenDays),
    loginPermitLimit,
    TimeSpan.FromSeconds(loginWindowSeconds));

var adminRoles = builder.Configuration.GetSection("Authorization:AdminRoles").Get<string[]>()
    ?? ["Administrador", "Admin"];
var staffRoles = builder.Configuration.GetSection("Authorization:StaffRoles").Get<string[]>()
    ?? adminRoles;

builder.Services.AddSingleton(jwtSettings);
builder.Services.AddSingleton(loginSecuritySettings);
builder.Services.AddSingleton<ILoginLockoutStore, InMemoryLoginLockoutStore>();
builder.Services.AddSingleton<IRefreshTokenStore, InMemoryRefreshTokenStore>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IIdentityService, IdentityService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IFinanceService, FinanceService>();

builder.Services.AddDbContextFactory<DB_MehiaDbContext>(options =>
    options.UseNpgsql(connectionString));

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
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy(AuthorizationPolicies.Admin, policy =>
        policy.RequireAuthenticatedUser().RequireRole(adminRoles));

    options.AddPolicy(AuthorizationPolicies.Staff, policy =>
        policy.RequireAuthenticatedUser().RequireRole(staffRoles));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthorizationPolicies.LoginRateLimit, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = loginPermitLimit,
                Window = loginSecuritySettings.LoginWindow,
                QueueLimit = 0
            }));
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("MehiaCors", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<AuthorizeOperationTransformer>();
});

var app = builder.Build();

if (usesEphemeralJwtKey)
{
    app.Logger.LogWarning(
        "Jwt:Key no configurada o menor a 32 caracteres; se generÃ³ una clave temporal de Development. " +
        "Configure Jwt:Key en producciÃ³n y los tokens actuales se invalidarÃ¡n al reiniciar.");
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseCors("MehiaCors");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();


