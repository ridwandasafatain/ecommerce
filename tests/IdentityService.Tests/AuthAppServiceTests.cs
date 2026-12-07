using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using IdentityService.Api.Data;
using IdentityService.Api.DTOs;
using IdentityService.Api.Exceptions;
using IdentityService.Api.Services;
using Xunit;

namespace IdentityService.Tests;

public class AuthAppServiceTests
{
    private static IdentityDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new IdentityDbContext(options);
    }

    private static JwtTokenGenerator CreateTokenGenerator()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "TestIssuer",
                ["Jwt:Audience"] = "TestAudience",
                ["Jwt:SigningKey"] = "test-signing-key-minimal-32-karakter-panjangnya"
            })
            .Build();

        return new JwtTokenGenerator(config);
    }

    [Fact]
    public async Task Register_Should_Hash_Password_Not_Store_Plaintext()
    {
        await using var context = CreateContext();
        var service = new AuthAppService(context, CreateTokenGenerator(), NullLogger<AuthAppService>.Instance);

        await service.RegisterAsync(new RegisterRequest("test@example.com", "P@ssw0rd123"));

        var user = await context.Users.FirstAsync();
        Assert.NotEqual("P@ssw0rd123", user.PasswordHash);
    }

    [Fact]
    public async Task Login_Should_Throw_When_Password_Is_Wrong()
    {
        await using var context = CreateContext();
        var service = new AuthAppService(context, CreateTokenGenerator(), NullLogger<AuthAppService>.Instance);

        await service.RegisterAsync(new RegisterRequest("test@example.com", "P@ssw0rd123"));

        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            service.LoginAsync(new LoginRequest("test@example.com", "salah")));
    }

    [Fact]
    public async Task Login_Should_Return_Token_Containing_Email_Claim()
    {
        await using var context = CreateContext();
        var service = new AuthAppService(context, CreateTokenGenerator(), NullLogger<AuthAppService>.Instance);

        await service.RegisterAsync(new RegisterRequest("test@example.com", "P@ssw0rd123"));
        var result = await service.LoginAsync(new LoginRequest("test@example.com", "P@ssw0rd123"));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.AccessToken);
        Assert.Contains(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Email && c.Value == "test@example.com");
    }

    [Fact]
    public async Task Refresh_Should_Reject_Already_Used_Token()
    {
        await using var context = CreateContext();
        var service = new AuthAppService(context, CreateTokenGenerator(), NullLogger<AuthAppService>.Instance);

        var registerResult = await service.RegisterAsync(new RegisterRequest("test@example.com", "P@ssw0rd123"));
        await service.RefreshAsync(registerResult.RefreshToken); // pemakaian pertama — sah, token lama langsung dicabut

        await Assert.ThrowsAsync<InvalidRefreshTokenException>(() =>
            service.RefreshAsync(registerResult.RefreshToken)); // pemakaian kedua — harus ditolak
    }

    [Fact]
    public async Task GetCurrentUser_Should_Return_Email_And_Role()
    {
        await using var context = CreateContext();
        var service = new AuthAppService(context, CreateTokenGenerator(), NullLogger<AuthAppService>.Instance);

        await service.RegisterAsync(new RegisterRequest("test@example.com", "P@ssw0rd123"));
        var user = await context.Users.FirstAsync();

        var result = await service.GetCurrentUserAsync(user.Id);

        Assert.Equal("test@example.com", result.Email);
        Assert.Equal("Customer", result.Role);
    }

    [Fact]
    public async Task GetCurrentUser_Should_Throw_When_User_Does_Not_Exist()
    {
        await using var context = CreateContext();
        var service = new AuthAppService(context, CreateTokenGenerator(), NullLogger<AuthAppService>.Instance);

        await Assert.ThrowsAsync<UserNotFoundException>(() => service.GetCurrentUserAsync(Guid.NewGuid()));
    }
}