using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;

namespace Backend.UnitTests.Services;

public class ColumnServiceTests
{
    private readonly KanbanDbContext _db;
    private readonly ColumnService _sut;

    public ColumnServiceTests()
    {
        _db = DbContextFactory.Create();
        _sut = new ColumnService(_db);
    }

    private async Task<(User owner, Board board)> SeedBoardWithOwner()
    {
        var owner = new User { Id = Guid.NewGuid(), GoogleId = "g-owner", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow };
        var board = new Board { Id = Guid.NewGuid(), Name = "Test Board", OwnerId = owner.Id, CreatedAt = DateTime.UtcNow };
        _db.Users.Add(owner);
        _db.Boards.Add(board);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = owner.Id, Role = BoardRole.Owner });
        await _db.SaveChangesAsync();
        return (owner, board);
    }

    [Fact]
    public async Task GetColumnsAsync_WithAccess_ReturnsOrderedColumns()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        _db.Columns.Add(new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Done", Order = 2 });
        _db.Columns.Add(new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Todo", Order = 0 });
        _db.Columns.Add(new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "In Progress", Order = 1 });
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.GetColumnsAsync(board.Id, owner.Id);

        // Assert
        result.Should().HaveCount(3);
        result[0].Name.Should().Be("Todo");
        result[1].Name.Should().Be("In Progress");
        result[2].Name.Should().Be("Done");
    }

    [Fact]
    public async Task GetColumnsAsync_WithoutAccess_ReturnsEmptyList()
    {
        // Arrange
        var (_, board) = await SeedBoardWithOwner();
        _db.Columns.Add(new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Todo", Order = 0 });
        await _db.SaveChangesAsync();
        var strangerId = Guid.NewGuid();

        // Act
        var result = await _sut.GetColumnsAsync(board.Id, strangerId);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateColumnAsync_AsEditor_CreatesWithNextOrder()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        _db.Columns.Add(new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Existing", Order = 0 });
        await _db.SaveChangesAsync();
        var request = new CreateColumnRequest("New Column");

        // Act
        var result = await _sut.CreateColumnAsync(board.Id, request, owner.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("New Column");
        result.Order.Should().Be(1);
    }

    [Fact]
    public async Task CreateColumnAsync_AsViewer_ReturnsNull()
    {
        // Arrange
        var (_, board) = await SeedBoardWithOwner();
        var viewer = new User { Id = Guid.NewGuid(), GoogleId = "g-viewer", Email = "viewer@test.com", Name = "Viewer", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(viewer);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = viewer.Id, Role = BoardRole.Viewer });
        await _db.SaveChangesAsync();
        var request = new CreateColumnRequest("Forbidden Column");

        // Act
        var result = await _sut.CreateColumnAsync(board.Id, request, viewer.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateColumnAsync_AsEditor_UpdatesName()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var column = new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Old Name", Order = 0 };
        _db.Columns.Add(column);
        await _db.SaveChangesAsync();
        var request = new UpdateColumnRequest("New Name");

        // Act
        var result = await _sut.UpdateColumnAsync(column.Id, request, owner.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("New Name");
    }

    [Fact]
    public async Task DeleteColumnAsync_AsEditor_DeletesColumn()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var column = new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Doomed", Order = 0 };
        _db.Columns.Add(column);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.DeleteColumnAsync(column.Id, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.Columns.Should().BeEmpty();
    }

    [Fact]
    public async Task ReorderColumnsAsync_ValidOrder_UpdatesAllOrders()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var col1 = new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "A", Order = 0 };
        var col2 = new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "B", Order = 1 };
        var col3 = new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "C", Order = 2 };
        _db.Columns.AddRange(col1, col2, col3);
        await _db.SaveChangesAsync();
        var request = new ReorderColumnsRequest(new List<Guid> { col3.Id, col1.Id, col2.Id });

        // Act
        var result = await _sut.ReorderColumnsAsync(board.Id, request, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.Columns.First(c => c.Id == col3.Id).Order.Should().Be(0);
        _db.Columns.First(c => c.Id == col1.Id).Order.Should().Be(1);
        _db.Columns.First(c => c.Id == col2.Id).Order.Should().Be(2);
    }

    [Fact]
    public async Task ReorderColumnsAsync_CountMismatch_ReturnsFalse()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        _db.Columns.Add(new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "A", Order = 0 });
        _db.Columns.Add(new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "B", Order = 1 });
        await _db.SaveChangesAsync();
        var request = new ReorderColumnsRequest(new List<Guid> { Guid.NewGuid() });

        // Act
        var result = await _sut.ReorderColumnsAsync(board.Id, request, owner.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task ReorderColumnsAsync_InvalidColumnId_ReturnsFalse()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var col = new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "A", Order = 0 };
        _db.Columns.Add(col);
        await _db.SaveChangesAsync();
        var request = new ReorderColumnsRequest(new List<Guid> { Guid.NewGuid() });

        // Act
        var result = await _sut.ReorderColumnsAsync(board.Id, request, owner.Id);

        // Assert
        result.Should().BeFalse();
    }
}
