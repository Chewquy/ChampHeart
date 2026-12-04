using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ChampHeart.API.Models;
using ChampHeart.API.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace ChampHeart.Tests.Services;

public class TokenServiceTests
{
    // Fake signing key exclusively for automated tests
    private const string TestKey =
        "ChampHeart-Only-For-Automated-Testing-123456789";

    private static IConfiguration CreateConfiguration(
        bool includeKey = true)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "ChampHeart.API",
            ["Jwt:Audience"] = "ChampHeart.MVC",
            ["Jwt:ExpirationMinutes"] = "60"
        };

        if (includeKey)
        {
            settings["Jwt:Key"] = TestKey;
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }

    private static Mock<UserManager<ApplicationUser>>
        CreateUserManager(params string[] roles)
    {
        var store = new Mock<IUserStore<ApplicationUser>>();

        var manager = new Mock<UserManager<ApplicationUser>>(
            store.Object,
            null!, null!, null!, null!,
            null!, null!, null!, null!);

        manager.Setup(m => m.GetRolesAsync(
                It.IsAny<ApplicationUser>()))
            .ReturnsAsync((IList<string>)roles.ToList());

        return manager;
    }

    private static ApplicationUser NewUser()
    {
        return new ApplicationUser
        {
            Id = "test-user-1",
            Email = "member@champheart.test",
            UserName = "member@champheart.test"
        };
    }

    [Theory]
    [InlineData("Member")]
    [InlineData("Admin")]
    public async Task GenerateToken_ValidUser_ContainsCorrectClaims(
    string role)
    {
        var manager = CreateUserManager(role);

        var service = new TokenService(
            CreateConfiguration(),
            manager.Object);

        var user = NewUser();

        var result = await service.GenerateTokenAsync(user);

        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.Equal(user.Id, result.UserId);
        Assert.Equal(user.Email, result.Email);
        Assert.Contains(role, result.Roles);

        var handler = new JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(result.Token);

        Assert.Contains(token.Claims, c =>
            c.Type == ClaimTypes.NameIdentifier &&
            c.Value == user.Id);

        Assert.Contains(token.Claims, c =>
            c.Type == ClaimTypes.Role &&
            c.Value == role);
    }

    [Fact]
    public async Task GenerateToken_ValidUser_ProducesValidSignedToken()
    {
        var manager = CreateUserManager("Member");

        var service = new TokenService(
            CreateConfiguration(),
            manager.Object);

        var before = DateTime.UtcNow;

        var result = await service.GenerateTokenAsync(
            NewUser());

        var handler = new JwtSecurityTokenHandler();

        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "ChampHeart.API",

            ValidateAudience = true,
            ValidAudience = "ChampHeart.MVC",

            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(TestKey)),

            ClockSkew = TimeSpan.Zero
        };

        var principal = handler.ValidateToken(
            result.Token,
            parameters,
            out var validatedToken);

        Assert.NotNull(principal);
        Assert.NotNull(validatedToken);

        Assert.InRange(
            result.ExpiresAt,
            before.AddMinutes(60),
            DateTime.UtcNow.AddMinutes(60));
    }

    [Fact]
    public async Task GenerateToken_MissingSigningKey_ThrowsException()
    {
        var manager = CreateUserManager("Member");

        var service = new TokenService(
            CreateConfiguration(includeKey: false),
            manager.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.GenerateTokenAsync(NewUser()));
    }
}