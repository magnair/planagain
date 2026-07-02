using Backend.Controllers;
using Backend.DTOs;
using Backend.Hubs;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using NSubstitute;

namespace Backend.UnitTests.Controllers;

public class ColumnsControllerTests
{
    private readonly IColumnService _columnService;
    private readonly IHubContext<KanbanHub> _hub;
    private readonly IClientProxy _clientProxy;
    private readonly ColumnsController _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public ColumnsControllerTests()
    {
        _columnService = Substitute.For<IColumnService>();
        _hub = Substitute.For<IHubContext<KanbanHub>>();
        _clientProxy = Substitute.For<IClientProxy>();

        var hubClients = Substitute.For<IHubClients>();
        _hub.Clients.Returns(hubClients);
        hubClients.Group(Arg.Any<string>()).Returns(_clientProxy);

        _sut = new ColumnsController(_columnService, _hub);
        ControllerTestHelper.SetupUser(_sut, _userId);
    }

    [Fact]
    public async Task GetColumns_ReturnsOkWithColumns()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        var columns = new List<ColumnDto> { new(Guid.NewGuid(), boardId, "Todo", 0) };
        _columnService.GetColumnsAsync(boardId, _userId).Returns(columns);

        // Act
        var result = await _sut.GetColumns(boardId);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(columns);
    }

    [Fact]
    public async Task CreateColumn_ReturnsOkAndBroadcasts()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        var request = new CreateColumnRequest("New Column");
        var column = new ColumnDto(Guid.NewGuid(), boardId, "New Column", 0);
        _columnService.CreateColumnAsync(boardId, request, _userId).Returns(column);

        // Act
        var result = await _sut.CreateColumn(boardId, request);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(column);
        await _clientProxy.Received(1).SendCoreAsync("ColumnCreated", Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateColumn_Forbidden_ReturnsForbid()
    {
        // Arrange
        var request = new CreateColumnRequest("Forbidden");
        _columnService.CreateColumnAsync(Arg.Any<Guid>(), request, _userId).Returns((ColumnDto?)null);

        // Act
        var result = await _sut.CreateColumn(Guid.NewGuid(), request);

        // Assert
        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task UpdateColumn_Found_ReturnsOkAndBroadcasts()
    {
        // Arrange
        var columnId = Guid.NewGuid();
        var boardId = Guid.NewGuid();
        var request = new UpdateColumnRequest("Updated");
        var column = new ColumnDto(columnId, boardId, "Updated", 0);
        _columnService.UpdateColumnAsync(columnId, request, _userId).Returns(column);

        // Act
        var result = await _sut.UpdateColumn(columnId, request);

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be(column);
        await _clientProxy.Received(1).SendCoreAsync("ColumnUpdated", Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateColumn_NotFound_ReturnsNotFound()
    {
        // Arrange
        var request = new UpdateColumnRequest("Updated");
        _columnService.UpdateColumnAsync(Arg.Any<Guid>(), request, _userId).Returns((ColumnDto?)null);

        // Act
        var result = await _sut.UpdateColumn(Guid.NewGuid(), request);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task DeleteColumn_Found_ReturnsNoContent()
    {
        // Arrange
        var columnId = Guid.NewGuid();
        _columnService.DeleteColumnAsync(columnId, _userId).Returns(true);

        // Act
        var result = await _sut.DeleteColumn(columnId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task DeleteColumn_NotFound_ReturnsNotFound()
    {
        // Arrange
        _columnService.DeleteColumnAsync(Arg.Any<Guid>(), _userId).Returns(false);

        // Act
        var result = await _sut.DeleteColumn(Guid.NewGuid());

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task ReorderColumns_Success_ReturnsNoContentAndBroadcasts()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        var request = new ReorderColumnsRequest(new List<Guid> { Guid.NewGuid(), Guid.NewGuid() });
        _columnService.ReorderColumnsAsync(boardId, request, _userId).Returns(true);

        // Act
        var result = await _sut.ReorderColumns(boardId, request);

        // Assert
        result.Should().BeOfType<NoContentResult>();
        await _clientProxy.Received(1).SendCoreAsync("ColumnsReordered", Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReorderColumns_Failure_ReturnsBadRequest()
    {
        // Arrange
        var request = new ReorderColumnsRequest(new List<Guid> { Guid.NewGuid() });
        _columnService.ReorderColumnsAsync(Arg.Any<Guid>(), request, _userId).Returns(false);

        // Act
        var result = await _sut.ReorderColumns(Guid.NewGuid(), request);

        // Assert
        result.Should().BeOfType<BadRequestResult>();
    }
}
