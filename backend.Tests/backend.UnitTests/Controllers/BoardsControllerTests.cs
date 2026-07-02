using Backend.Controllers;
using Backend.DTOs;
using Backend.Hubs;
using Backend.Models;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using NSubstitute;

namespace Backend.UnitTests.Controllers;

public class BoardsControllerTests
{
    private readonly IBoardService _boardService;
    private readonly IHubContext<KanbanHub> _hub;
    private readonly IClientProxy _clientProxy;
    private readonly BoardsController _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public BoardsControllerTests()
    {
        _boardService = Substitute.For<IBoardService>();
        _hub = Substitute.For<IHubContext<KanbanHub>>();
        _clientProxy = Substitute.For<IClientProxy>();

        var hubClients = Substitute.For<IHubClients>();
        _hub.Clients.Returns(hubClients);
        hubClients.Group(Arg.Any<string>()).Returns(_clientProxy);

        _sut = new BoardsController(_boardService, _hub);
        ControllerTestHelper.SetupUser(_sut, _userId);
    }

    private BoardDto CreateBoardDto(Guid? id = null) =>
        new(id ?? Guid.NewGuid(), "Board", null,
            new UserDto(_userId, "owner@test.com", "Owner", null),
            BoardRole.Owner, DateTime.UtcNow, 1);

    [Fact]
    public async Task GetBoards_ReturnsOkWithBoardsList()
    {
        // Arrange
        var boards = new List<BoardDto> { CreateBoardDto() };
        _boardService.GetBoardsForUserAsync(_userId).Returns(boards);

        // Act
        var result = await _sut.GetBoards();

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(boards);
    }

    [Fact]
    public async Task CreateBoard_ReturnsCreatedWithBoard()
    {
        // Arrange
        var request = new CreateBoardRequest("New Board", null);
        var board = CreateBoardDto();
        _boardService.CreateBoardAsync(request, _userId).Returns(board);

        // Act
        var result = await _sut.CreateBoard(request);

        // Assert
        var created = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.Value.Should().Be(board);
    }

    [Fact]
    public async Task GetBoard_Found_ReturnsOk()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        var board = CreateBoardDto(boardId);
        _boardService.GetBoardByIdAsync(boardId, _userId).Returns(board);

        // Act
        var result = await _sut.GetBoard(boardId);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(board);
    }

    [Fact]
    public async Task GetBoard_NotFound_ReturnsNotFound()
    {
        // Arrange
        _boardService.GetBoardByIdAsync(Arg.Any<Guid>(), _userId).Returns((BoardDto?)null);

        // Act
        var result = await _sut.GetBoard(Guid.NewGuid());

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task UpdateBoard_Found_ReturnsOk()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        var request = new UpdateBoardRequest("Updated", null);
        var board = CreateBoardDto(boardId);
        _boardService.UpdateBoardAsync(boardId, request, _userId).Returns(board);

        // Act
        var result = await _sut.UpdateBoard(boardId, request);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(board);
    }

    [Fact]
    public async Task UpdateBoard_NotFound_ReturnsNotFound()
    {
        // Arrange
        var request = new UpdateBoardRequest("Updated", null);
        _boardService.UpdateBoardAsync(Arg.Any<Guid>(), request, _userId).Returns((BoardDto?)null);

        // Act
        var result = await _sut.UpdateBoard(Guid.NewGuid(), request);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task DeleteBoard_Found_ReturnsNoContent()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        _boardService.DeleteBoardAsync(boardId, _userId).Returns(true);

        // Act
        var result = await _sut.DeleteBoard(boardId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task DeleteBoard_NotFound_ReturnsNotFound()
    {
        // Arrange
        _boardService.DeleteBoardAsync(Arg.Any<Guid>(), _userId).Returns(false);

        // Act
        var result = await _sut.DeleteBoard(Guid.NewGuid());

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task AddMember_Success_ReturnsOkAndBroadcasts()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        var request = new AddMemberRequest("user@test.com", BoardRole.Editor);
        var member = new BoardMemberDto(Guid.NewGuid(), "User", "user@test.com", null, BoardRole.Editor);
        _boardService.AddMemberAsync(boardId, request, _userId).Returns(member);

        // Act
        var result = await _sut.AddMember(boardId, request);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(member);
        await _clientProxy.Received(1).SendCoreAsync("MemberAdded", Arg.Is<object?[]>(a => a[0]!.Equals(member)), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddMember_Failure_ReturnsBadRequest()
    {
        // Arrange
        var request = new AddMemberRequest("noone@test.com", BoardRole.Editor);
        _boardService.AddMemberAsync(Arg.Any<Guid>(), request, _userId).Returns((BoardMemberDto?)null);

        // Act
        var result = await _sut.AddMember(Guid.NewGuid(), request);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task UpdateMemberRole_Success_ReturnsNoContent()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var request = new UpdateMemberRoleRequest(BoardRole.Editor);
        _boardService.UpdateMemberRoleAsync(boardId, memberId, request, _userId).Returns(true);

        // Act
        var result = await _sut.UpdateMemberRole(boardId, memberId, request);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task UpdateMemberRole_Failure_ReturnsNotFound()
    {
        // Arrange
        var request = new UpdateMemberRoleRequest(BoardRole.Editor);
        _boardService.UpdateMemberRoleAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), request, _userId).Returns(false);

        // Act
        var result = await _sut.UpdateMemberRole(Guid.NewGuid(), Guid.NewGuid(), request);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task RemoveMember_Success_ReturnsNoContent()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        _boardService.RemoveMemberAsync(boardId, memberId, _userId).Returns(true);

        // Act
        var result = await _sut.RemoveMember(boardId, memberId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task RemoveMember_Failure_ReturnsNotFound()
    {
        // Arrange
        _boardService.RemoveMemberAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), _userId).Returns(false);

        // Act
        var result = await _sut.RemoveMember(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetMembers_ReturnsOkWithMembersList()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        var members = new List<BoardMemberDto>
        {
            new(Guid.NewGuid(), "User", "user@test.com", null, BoardRole.Editor)
        };
        _boardService.GetMembersAsync(boardId, _userId).Returns(members);

        // Act
        var result = await _sut.GetMembers(boardId);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(members);
    }
}
