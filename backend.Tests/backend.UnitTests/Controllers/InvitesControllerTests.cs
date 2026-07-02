using Backend.Controllers;
using Backend.DTOs;
using Backend.Models;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Backend.UnitTests.Controllers;

public class InvitesControllerTests
{
    private readonly IBoardInviteService _inviteService;
    private readonly InvitesController _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public InvitesControllerTests()
    {
        _inviteService = Substitute.For<IBoardInviteService>();
        _sut = new InvitesController(_inviteService);
        ControllerTestHelper.SetupUser(_sut, _userId);
    }

    [Fact]
    public async Task CreateInvite_Success_ReturnsOk()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        var request = new CreateInviteRequest(BoardRole.Editor);
        var invite = new BoardInviteDto(Guid.NewGuid(), "ABCD1234", BoardRole.Editor, DateTime.UtcNow);
        _inviteService.CreateInviteAsync(boardId, request, _userId).Returns(invite);

        // Act
        var result = await _sut.CreateInvite(boardId, request);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(invite);
    }

    [Fact]
    public async Task CreateInvite_Failure_ReturnsForbid()
    {
        // Arrange
        var request = new CreateInviteRequest(BoardRole.Editor);
        _inviteService.CreateInviteAsync(Arg.Any<Guid>(), request, _userId).Returns((BoardInviteDto?)null);

        // Act
        var result = await _sut.CreateInvite(Guid.NewGuid(), request);

        // Assert
        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task GetInvites_ReturnsOkWithList()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        var invites = new List<BoardInviteDto> { new(Guid.NewGuid(), "ABCD1234", BoardRole.Editor, DateTime.UtcNow) };
        _inviteService.GetInvitesAsync(boardId, _userId).Returns(invites);

        // Act
        var result = await _sut.GetInvites(boardId);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(invites);
    }

    [Fact]
    public async Task RevokeInvite_Success_ReturnsNoContent()
    {
        // Arrange
        var inviteId = Guid.NewGuid();
        _inviteService.RevokeInviteAsync(inviteId, _userId).Returns(true);

        // Act
        var result = await _sut.RevokeInvite(Guid.NewGuid(), inviteId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task RevokeInvite_Failure_ReturnsNotFound()
    {
        // Arrange
        _inviteService.RevokeInviteAsync(Arg.Any<Guid>(), _userId).Returns(false);

        // Act
        var result = await _sut.RevokeInvite(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task RedeemInvite_Success_ReturnsOk()
    {
        // Arrange
        var request = new RedeemInviteRequest("ABCD1234");
        var board = new BoardDto(Guid.NewGuid(), "Board", null,
            new UserDto(Guid.NewGuid(), "owner@test.com", "Owner", null),
            BoardRole.Editor, DateTime.UtcNow, 2);
        _inviteService.RedeemInviteAsync(request, _userId).Returns(board);

        // Act
        var result = await _sut.RedeemInvite(request);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(board);
    }

    [Fact]
    public async Task RedeemInvite_InvalidCode_ReturnsBadRequest()
    {
        // Arrange
        var request = new RedeemInviteRequest("INVALID!");
        _inviteService.RedeemInviteAsync(request, _userId).Returns((BoardDto?)null);

        // Act
        var result = await _sut.RedeemInvite(request);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
    }
}
