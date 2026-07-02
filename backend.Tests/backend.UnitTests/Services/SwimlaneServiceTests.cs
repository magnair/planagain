using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;

namespace Backend.UnitTests.Services;

public class SwimlaneServiceTests
{
    private readonly KanbanDbContext _db;
    private readonly SwimlaneService _sut;

    public SwimlaneServiceTests()
    {
        _db = DbContextFactory.Create();
        _sut = new SwimlaneService(_db);
    }

    private async Task<(User owner, Board board)> SeedBoardWithOwner()
    {
        var owner = new User { Id = Guid.NewGuid(), GoogleId = $"g-{Guid.NewGuid()}", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow };
        var board = new Board { Id = Guid.NewGuid(), Name = "Test Board", OwnerId = owner.Id, CreatedAt = DateTime.UtcNow };
        _db.Users.Add(owner);
        _db.Boards.Add(board);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = owner.Id, Role = BoardRole.Owner });
        await _db.SaveChangesAsync();
        return (owner, board);
    }

    [Fact]
    public async Task GetSwimlanesAsync_WithAccess_ReturnsOrderedSwimlanes()
    {
        var (owner, board) = await SeedBoardWithOwner();
        _db.Swimlanes.Add(new Swimlane { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Beta", Order = 1 });
        _db.Swimlanes.Add(new Swimlane { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Alpha", Order = 0 });
        await _db.SaveChangesAsync();

        var result = await _sut.GetSwimlanesAsync(board.Id, owner.Id);

        result.Should().HaveCount(2);
        result[0].Name.Should().Be("Alpha");
        result[1].Name.Should().Be("Beta");
    }

    [Fact]
    public async Task GetSwimlanesAsync_WithoutAccess_ReturnsEmpty()
    {
        var (_, board) = await SeedBoardWithOwner();
        _db.Swimlanes.Add(new Swimlane { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Hidden", Order = 0 });
        await _db.SaveChangesAsync();

        var result = await _sut.GetSwimlanesAsync(board.Id, Guid.NewGuid());

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateSwimlaneAsync_AsOwner_CreatesWithNextOrder()
    {
        var (owner, board) = await SeedBoardWithOwner();
        _db.Swimlanes.Add(new Swimlane { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Existing", Order = 0 });
        await _db.SaveChangesAsync();

        var result = await _sut.CreateSwimlaneAsync(board.Id, new CreateSwimlaneRequest("New Lane"), owner.Id);

        result.Should().NotBeNull();
        result!.Name.Should().Be("New Lane");
        result.Order.Should().Be(1);
    }

    [Fact]
    public async Task CreateSwimlaneAsync_AsViewer_ReturnsNull()
    {
        var (_, board) = await SeedBoardWithOwner();
        var viewer = new User { Id = Guid.NewGuid(), GoogleId = $"g-{Guid.NewGuid()}", Email = "v@test.com", Name = "Viewer", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(viewer);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = viewer.Id, Role = BoardRole.Viewer });
        await _db.SaveChangesAsync();

        var result = await _sut.CreateSwimlaneAsync(board.Id, new CreateSwimlaneRequest("Forbidden"), viewer.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateSwimlaneAsync_AsOwner_UpdatesName()
    {
        var (owner, board) = await SeedBoardWithOwner();
        var swimlane = new Swimlane { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Old", Order = 0 };
        _db.Swimlanes.Add(swimlane);
        await _db.SaveChangesAsync();

        var result = await _sut.UpdateSwimlaneAsync(swimlane.Id, new UpdateSwimlaneRequest("New"), owner.Id);

        result.Should().NotBeNull();
        result!.Name.Should().Be("New");
    }

    [Fact]
    public async Task DeleteSwimlaneAsync_AsOwner_DeletesSwimlane()
    {
        var (owner, board) = await SeedBoardWithOwner();
        var swimlane = new Swimlane { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Doomed", Order = 0 };
        _db.Swimlanes.Add(swimlane);
        await _db.SaveChangesAsync();

        var result = await _sut.DeleteSwimlaneAsync(swimlane.Id, owner.Id);

        result.Should().BeTrue();
        _db.Swimlanes.Should().BeEmpty();
    }

    [Fact]
    public async Task ReorderSwimlanesAsync_ValidOrder_UpdatesOrders()
    {
        var (owner, board) = await SeedBoardWithOwner();
        var sl1 = new Swimlane { Id = Guid.NewGuid(), BoardId = board.Id, Name = "A", Order = 0 };
        var sl2 = new Swimlane { Id = Guid.NewGuid(), BoardId = board.Id, Name = "B", Order = 1 };
        _db.Swimlanes.AddRange(sl1, sl2);
        await _db.SaveChangesAsync();

        var result = await _sut.ReorderSwimlanesAsync(board.Id, new ReorderSwimlanesRequest(new List<Guid> { sl2.Id, sl1.Id }), owner.Id);

        result.Should().BeTrue();
        _db.Swimlanes.First(s => s.Id == sl2.Id).Order.Should().Be(0);
        _db.Swimlanes.First(s => s.Id == sl1.Id).Order.Should().Be(1);
    }

    [Fact]
    public async Task ReorderSwimlanesAsync_CountMismatch_ReturnsFalse()
    {
        var (owner, board) = await SeedBoardWithOwner();
        _db.Swimlanes.Add(new Swimlane { Id = Guid.NewGuid(), BoardId = board.Id, Name = "A", Order = 0 });
        _db.Swimlanes.Add(new Swimlane { Id = Guid.NewGuid(), BoardId = board.Id, Name = "B", Order = 1 });
        await _db.SaveChangesAsync();

        var result = await _sut.ReorderSwimlanesAsync(board.Id, new ReorderSwimlanesRequest(new List<Guid> { Guid.NewGuid() }), owner.Id);

        result.Should().BeFalse();
    }
}
