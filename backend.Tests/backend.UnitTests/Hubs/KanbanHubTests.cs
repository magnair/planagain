using Backend.Hubs;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using NSubstitute;

namespace Backend.UnitTests.Hubs;

public class KanbanHubTests
{
    private readonly KanbanHub _sut;
    private readonly IGroupManager _groups;

    public KanbanHubTests()
    {
        _sut = new KanbanHub();
        _groups = Substitute.For<IGroupManager>();

        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns("test-connection-id");
        _sut.Context = context;
        _sut.Groups = _groups;
    }

    [Fact]
    public async Task JoinBoard_AddsConnectionToGroup()
    {
        // Arrange
        var boardId = "board-123";

        // Act
        await _sut.JoinBoard(boardId);

        // Assert
        await _groups.Received(1).AddToGroupAsync("test-connection-id", $"board-{boardId}", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LeaveBoard_RemovesConnectionFromGroup()
    {
        // Arrange
        var boardId = "board-456";

        // Act
        await _sut.LeaveBoard(boardId);

        // Assert
        await _groups.Received(1).RemoveFromGroupAsync("test-connection-id", $"board-{boardId}", Arg.Any<CancellationToken>());
    }
}
