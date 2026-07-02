using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;

namespace Backend.UnitTests.Services;

public class ChecklistServiceTests
{
    private readonly KanbanDbContext _db;
    private readonly ChecklistService _sut;

    public ChecklistServiceTests()
    {
        _db = DbContextFactory.Create();
        _sut = new ChecklistService(_db);
    }

    private async Task<(User owner, Board board, Column column, Card card)> SeedCardWithOwner()
    {
        var owner = new User { Id = Guid.NewGuid(), GoogleId = $"g-{Guid.NewGuid()}", Email = "o@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow };
        var board = new Board { Id = Guid.NewGuid(), Name = "Board", OwnerId = owner.Id, CreatedAt = DateTime.UtcNow };
        var column = new Column { Id = Guid.NewGuid(), BoardId = board.Id, Name = "Col", Order = 0 };
        var card = new Card { Id = Guid.NewGuid(), ColumnId = column.Id, Title = "Card", Priority = CardPriority.Medium, Order = 0, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        _db.Users.Add(owner);
        _db.Boards.Add(board);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = owner.Id, Role = BoardRole.Owner });
        _db.Columns.Add(column);
        _db.Cards.Add(card);
        await _db.SaveChangesAsync();
        return (owner, board, column, card);
    }

    [Fact]
    public async Task GetItemsAsync_WithAccess_ReturnsOrderedItems()
    {
        var (owner, _, _, card) = await SeedCardWithOwner();
        _db.ChecklistItems.Add(new ChecklistItem { Id = Guid.NewGuid(), CardId = card.Id, Title = "B", IsCompleted = false, Order = 1 });
        _db.ChecklistItems.Add(new ChecklistItem { Id = Guid.NewGuid(), CardId = card.Id, Title = "A", IsCompleted = true, Order = 0 });
        await _db.SaveChangesAsync();

        var result = await _sut.GetItemsAsync(card.Id, owner.Id);

        result.Should().HaveCount(2);
        result[0].Title.Should().Be("A");
        result[1].Title.Should().Be("B");
    }

    [Fact]
    public async Task GetItemsAsync_WithoutAccess_ReturnsEmpty()
    {
        var (_, _, _, card) = await SeedCardWithOwner();

        var result = await _sut.GetItemsAsync(card.Id, Guid.NewGuid());

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateItemAsync_AsOwner_CreatesWithNextOrder()
    {
        var (owner, _, _, card) = await SeedCardWithOwner();
        _db.ChecklistItems.Add(new ChecklistItem { Id = Guid.NewGuid(), CardId = card.Id, Title = "Existing", IsCompleted = false, Order = 0 });
        await _db.SaveChangesAsync();

        var result = await _sut.CreateItemAsync(card.Id, new CreateChecklistItemRequest("New Item"), owner.Id);

        result.Should().NotBeNull();
        result!.Title.Should().Be("New Item");
        result.IsCompleted.Should().BeFalse();
        result.Order.Should().Be(1);
    }

    [Fact]
    public async Task UpdateItemAsync_TogglesCompletion()
    {
        var (owner, _, _, card) = await SeedCardWithOwner();
        var item = new ChecklistItem { Id = Guid.NewGuid(), CardId = card.Id, Title = "Do it", IsCompleted = false, Order = 0 };
        _db.ChecklistItems.Add(item);
        await _db.SaveChangesAsync();

        var result = await _sut.UpdateItemAsync(item.Id, new UpdateChecklistItemRequest("Do it", true), owner.Id);

        result.Should().NotBeNull();
        result!.IsCompleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteItemAsync_AsOwner_DeletesItem()
    {
        var (owner, _, _, card) = await SeedCardWithOwner();
        var item = new ChecklistItem { Id = Guid.NewGuid(), CardId = card.Id, Title = "Remove me", IsCompleted = false, Order = 0 };
        _db.ChecklistItems.Add(item);
        await _db.SaveChangesAsync();

        var result = await _sut.DeleteItemAsync(item.Id, owner.Id);

        result.Should().BeTrue();
        _db.ChecklistItems.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateItemAsync_AsViewer_ReturnsNull()
    {
        var (_, board, _, card) = await SeedCardWithOwner();
        var viewer = new User { Id = Guid.NewGuid(), GoogleId = $"g-{Guid.NewGuid()}", Email = "v@test.com", Name = "Viewer", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(viewer);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = viewer.Id, Role = BoardRole.Viewer });
        await _db.SaveChangesAsync();

        var result = await _sut.CreateItemAsync(card.Id, new CreateChecklistItemRequest("Forbidden"), viewer.Id);

        result.Should().BeNull();
    }
}
