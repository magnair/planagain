using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;

namespace Backend.UnitTests.Services;

public class CardLinkServiceTests
{
    private readonly KanbanDbContext _db;
    private readonly CardLinkService _sut;

    public CardLinkServiceTests()
    {
        _db = DbContextFactory.Create();
        _sut = new CardLinkService(_db);
    }

    private async Task<(User owner, Board board, Card card)> SeedCardWithOwner()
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
        return (owner, board, card);
    }

    [Fact]
    public async Task GetLinksAsync_WithAccess_ReturnsLinks()
    {
        var (owner, _, card) = await SeedCardWithOwner();
        _db.CardLinks.Add(new CardLink { Id = Guid.NewGuid(), CardId = card.Id, Url = "https://example.com", Title = "Example" });
        await _db.SaveChangesAsync();

        var result = await _sut.GetLinksAsync(card.Id, owner.Id);

        result.Should().HaveCount(1);
        result[0].Url.Should().Be("https://example.com");
        result[0].Title.Should().Be("Example");
    }

    [Fact]
    public async Task GetLinksAsync_WithoutAccess_ReturnsEmpty()
    {
        var (_, _, card) = await SeedCardWithOwner();
        _db.CardLinks.Add(new CardLink { Id = Guid.NewGuid(), CardId = card.Id, Url = "https://secret.com" });
        await _db.SaveChangesAsync();

        var result = await _sut.GetLinksAsync(card.Id, Guid.NewGuid());

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateLinkAsync_AsOwner_CreatesLink()
    {
        var (owner, _, card) = await SeedCardWithOwner();

        var result = await _sut.CreateLinkAsync(card.Id, new CreateCardLinkRequest("https://example.com", "My Link"), owner.Id);

        result.Should().NotBeNull();
        result!.Url.Should().Be("https://example.com");
        result.Title.Should().Be("My Link");
    }

    [Fact]
    public async Task CreateLinkAsync_WithoutTitle_CreatesLinkWithNullTitle()
    {
        var (owner, _, card) = await SeedCardWithOwner();

        var result = await _sut.CreateLinkAsync(card.Id, new CreateCardLinkRequest("https://example.com", null), owner.Id);

        result.Should().NotBeNull();
        result!.Title.Should().BeNull();
    }

    [Fact]
    public async Task CreateLinkAsync_AsViewer_ReturnsNull()
    {
        var (_, board, card) = await SeedCardWithOwner();
        var viewer = new User { Id = Guid.NewGuid(), GoogleId = $"g-{Guid.NewGuid()}", Email = "v@test.com", Name = "Viewer", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(viewer);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = viewer.Id, Role = BoardRole.Viewer });
        await _db.SaveChangesAsync();

        var result = await _sut.CreateLinkAsync(card.Id, new CreateCardLinkRequest("https://example.com", null), viewer.Id);

        result.Should().BeNull();
    }

    [Fact]
    public async Task DeleteLinkAsync_AsOwner_DeletesLink()
    {
        var (owner, _, card) = await SeedCardWithOwner();
        var link = new CardLink { Id = Guid.NewGuid(), CardId = card.Id, Url = "https://gone.com" };
        _db.CardLinks.Add(link);
        await _db.SaveChangesAsync();

        var result = await _sut.DeleteLinkAsync(link.Id, owner.Id);

        result.Should().BeTrue();
        _db.CardLinks.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteLinkAsync_WithoutAccess_ReturnsFalse()
    {
        var (_, _, card) = await SeedCardWithOwner();
        var link = new CardLink { Id = Guid.NewGuid(), CardId = card.Id, Url = "https://safe.com" };
        _db.CardLinks.Add(link);
        await _db.SaveChangesAsync();

        var result = await _sut.DeleteLinkAsync(link.Id, Guid.NewGuid());

        result.Should().BeFalse();
        _db.CardLinks.Should().HaveCount(1);
    }
}
