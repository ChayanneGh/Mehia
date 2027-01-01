using Mehia.Api.Security;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;

namespace Mehia.Application.Tests;

public sealed class AuthServiceTests
{
    private static (AuthService Service, TestDbContextFactory Factory) CreateSut(string testName, int maxFailedAttempts = 5)
    {
        var factory = new TestDbContextFactory(testName);
        var jwt = new JwtSettings(
            "test-signing-key-with-at-least-32-characters",
            "Mehia.Api", "Mehia.Client", 60);
        var settings = new LoginSecuritySettings(
            maxFailedAttempts, TimeSpan.FromMinutes(15), TimeSpan.FromDays(7), 100, TimeSpan.FromMinutes(1));
        var service = new AuthService(
            factory,
            new JwtTokenService(jwt),
            new InMemoryLoginLockoutStore(),
            new InMemoryRefreshTokenStore(),
            settings,
            NullLogger<AuthService>.Instance);
        return (service, factory);
    }

    private static async Task SeedUserAsync(
        TestDbContextFactory factory,
        string email = "admin@mehia.com",
        string password = "CambiarEstaClave123!",
        bool active = true)
    {
        await using var db = await factory.CreateDbContextAsync();
        db.Roles.Add(new Role { Nombre = "Administrador" });
        await db.SaveChangesAsync();

        var user = new Usuario
        {
            IdRol = 1,
            Nombrecompleto = "Admin Mehia",
            Email = email,
            Activo = active,
            Fechacreacion = DateTime.UtcNow
        };
        user.Passwordhash = new PasswordHasher<Usuario>().HashPassword(user, password);
        db.Usuarios.Add(user);
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsTokens()
    {
        var (service, factory) = CreateSut(nameof(LoginAsync_WithValidCredentials_ReturnsTokens));
        await SeedUserAsync(factory);

        var result = await service.LoginAsync(
            new LoginRequest { Email = " ADMIN@mehia.com ", Password = "CambiarEstaClave123!" },
            CancellationToken.None);

        Assert.Equal(LoginStatus.Success, result.Status);
        Assert.NotNull(result.Response);
        Assert.False(string.IsNullOrWhiteSpace(result.Response!.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.Response.RefreshToken));
        Assert.Equal("Administrador", result.Response.Role);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ReturnsInvalidCredentials()
    {
        var (service, factory) = CreateSut(nameof(LoginAsync_WithWrongPassword_ReturnsInvalidCredentials));
        await SeedUserAsync(factory);

        var result = await service.LoginAsync(
            new LoginRequest { Email = "admin@mehia.com", Password = "Incorrecta123!" },
            CancellationToken.None);

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Null(result.Response);
    }

    [Fact]
    public async Task LoginAsync_WithInactiveUser_ReturnsInvalidCredentials()
    {
        var (service, factory) = CreateSut(nameof(LoginAsync_WithInactiveUser_ReturnsInvalidCredentials));
        await SeedUserAsync(factory, active: false);

        var result = await service.LoginAsync(
            new LoginRequest { Email = "admin@mehia.com", Password = "CambiarEstaClave123!" },
            CancellationToken.None);

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Null(result.Response);
    }

    [Fact]
    public async Task LoginAsync_AfterMaxFailedAttempts_ReturnsLocked()
    {
        var (service, factory) = CreateSut(nameof(LoginAsync_AfterMaxFailedAttempts_ReturnsLocked), maxFailedAttempts: 2);
        await SeedUserAsync(factory);

        for (var i = 0; i < 2; i++)
        {
            var failed = await service.LoginAsync(
                new LoginRequest { Email = "admin@mehia.com", Password = "Incorrecta" }, CancellationToken.None);
            Assert.Equal(LoginStatus.InvalidCredentials, failed.Status);
        }

        var locked = await service.LoginAsync(
            new LoginRequest { Email = "admin@mehia.com", Password = "CambiarEstaClave123!" }, CancellationToken.None);
        Assert.Equal(LoginStatus.Locked, locked.Status);
    }

    [Fact]
    public async Task RefreshAsync_RefreshTokenIsSingleUse_AndCanBeRevoked()
    {
        var (service, factory) = CreateSut(nameof(RefreshAsync_RefreshTokenIsSingleUse_AndCanBeRevoked));
        await SeedUserAsync(factory);

        var login = await service.LoginAsync(
            new LoginRequest { Email = "admin@mehia.com", Password = "CambiarEstaClave123!" }, CancellationToken.None);
        Assert.Equal(LoginStatus.Success, login.Status);
        var token = login.Response!.RefreshToken;

        var refreshed = await service.RefreshAsync(new RefreshTokenRequest { RefreshToken = token }, CancellationToken.None);
        Assert.NotNull(refreshed);
        Assert.Equal(login.Response.UserId, refreshed!.UserId);

        var replay = await service.RefreshAsync(new RefreshTokenRequest { RefreshToken = token }, CancellationToken.None);
        Assert.Null(replay);

        var revoked = await service.LoginAsync(
            new LoginRequest { Email = "admin@mehia.com", Password = "CambiarEstaClave123!" }, CancellationToken.None);
        service.RevokeRefreshToken(revoked.Response!.RefreshToken);
        Assert.Null(await service.RefreshAsync(
            new RefreshTokenRequest { RefreshToken = revoked.Response.RefreshToken }, CancellationToken.None));
    }
}
