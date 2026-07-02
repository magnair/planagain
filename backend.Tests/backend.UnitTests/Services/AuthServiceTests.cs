using System.Security.Claims;
using Backend.Data;
using Backend.Models;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using NSubstitute;

namespace Backend.UnitTests.Services;

public class AuthServiceTests
{
    private readonly KanbanDbContext _db;
    private readonly IConfiguration _config;
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _db = DbContextFactory.Create();

        _config = Substitute.For<IConfiguration>();
        var jwtSection = Substitute.For<IConfigurationSection>();
        _config.GetSection("Jwt").Returns(jwtSection);
        jwtSection["Secret"].Returns("this-is-a-test-secret-key-min-32-chars!!");
        jwtSection["Issuer"].Returns("test-issuer");
        jwtSection["Audience"].Returns("test-audience");
        jwtSection["ExpiryMinutes"].Returns("60");

        _sut = new AuthService(_db, _config);
    }

    private static ClaimsPrincipal CreateGooglePrincipal(string googleId, string email, string? name = null, string? picture = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, googleId),
            new(ClaimTypes.Email, email)
        };
        if (name is not null) claims.Add(new Claim(ClaimTypes.Name, name));
        if (picture is not null) claims.Add(new Claim("urn:google:picture", picture));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Google"));
    }

    [Fact]
    public async Task HandleGoogleCallbackAsync_NewUser_CreatesUserAndReturnsToken()
    {
        // Arrange
        var principal = CreateGooglePrincipal("google-123", "test@example.com", "Test User", "https://avatar.url");

        // Act
        var token = await _sut.HandleGoogleCallbackAsync(principal);

        // Assert
        token.Should().NotBeNullOrEmpty();
        var user = _db.Users.Single();
        user.GoogleId.Should().Be("google-123");
        user.Email.Should().Be("test@example.com");
        user.Name.Should().Be("Test User");
        user.AvatarUrl.Should().Be("https://avatar.url");
    }

    [Fact]
    public async Task HandleGoogleCallbackAsync_ExistingGoogleId_UpdatesUserAndReturnsToken()
    {
        // Arrange
        var existingUser = new User
        {
            Id = Guid.NewGuid(), GoogleId = "google-123", Email = "test@example.com",
            Name = "Old Name", CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(existingUser);
        await _db.SaveChangesAsync();

        var principal = CreateGooglePrincipal("google-123", "test@example.com", "New Name", "https://new-avatar.url");

        // Act
        var token = await _sut.HandleGoogleCallbackAsync(principal);

        // Assert
        token.Should().NotBeNullOrEmpty();
        var user = _db.Users.Single();
        user.Name.Should().Be("New Name");
        user.AvatarUrl.Should().Be("https://new-avatar.url");
    }

    [Fact]
    public async Task HandleGoogleCallbackAsync_ExistingEmail_LinksGoogleIdAndReturnsToken()
    {
        // Arrange
        var existingUser = new User
        {
            Id = Guid.NewGuid(), GoogleId = "old-google-id", Email = "test@example.com",
            Name = "Test User", CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(existingUser);
        await _db.SaveChangesAsync();

        var principal = CreateGooglePrincipal("new-google-id", "test@example.com", "Updated Name");

        // Act
        var token = await _sut.HandleGoogleCallbackAsync(principal);

        // Assert
        token.Should().NotBeNullOrEmpty();
        var user = _db.Users.Single();
        user.GoogleId.Should().Be("new-google-id");
        user.Name.Should().Be("Updated Name");
    }

    [Fact]
    public async Task GetCurrentUserAsync_ValidId_ReturnsUserDto()
    {
        // Arrange
        var user = new User
        {
            Id = Guid.NewGuid(), GoogleId = "g-1", Email = "test@example.com",
            Name = "Test User", AvatarUrl = "https://avatar.url", CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.GetCurrentUserAsync(user.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(user.Id);
        result.Email.Should().Be("test@example.com");
        result.Name.Should().Be("Test User");
    }

    [Fact]
    public async Task GetCurrentUserAsync_InvalidId_ReturnsNull()
    {
        // Arrange
        var unknownId = Guid.NewGuid();

        // Act
        var result = await _sut.GetCurrentUserAsync(unknownId);

        // Assert
        result.Should().BeNull();
    }
}
