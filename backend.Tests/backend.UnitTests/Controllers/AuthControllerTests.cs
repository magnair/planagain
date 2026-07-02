using Backend.Controllers;
using Backend.DTOs;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Backend.UnitTests.Controllers;

public class AuthControllerTests
{
    private readonly IAuthService _authService;
    private readonly AuthController _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public AuthControllerTests()
    {
        _authService = Substitute.For<IAuthService>();
        var config = Substitute.For<Microsoft.Extensions.Configuration.IConfiguration>();
        _sut = new AuthController(_authService, config);
        ControllerTestHelper.SetupUser(_sut, _userId);
    }

    [Fact]
    public async Task Me_Authenticated_ReturnsUser()
    {
        // Arrange
        var userDto = new UserDto(_userId, "test@test.com", "Test", null);
        _authService.GetCurrentUserAsync(_userId).Returns(userDto);

        // Act
        var result = await _sut.Me();

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(userDto);
    }

    [Fact]
    public async Task Me_UserNotFound_ReturnsNotFound()
    {
        // Arrange
        _authService.GetCurrentUserAsync(_userId).Returns((UserDto?)null);

        // Act
        var result = await _sut.Me();

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }
}
