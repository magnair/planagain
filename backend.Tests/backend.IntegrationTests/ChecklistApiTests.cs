using System.Net;
using System.Net.Http.Json;
using Backend.DTOs;
using Backend.Models;
using FluentAssertions;

namespace Backend.IntegrationTests;

public class ChecklistApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly HttpClient _client;

    public ChecklistApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateAuthenticatedClient(_userId, "owner@test.com", "Owner");
    }

    private Guid SeedCardWithUser()
    {
        var boardId = Guid.NewGuid();
        var columnId = Guid.NewGuid();
        var cardId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            if (!db.Users.Any(u => u.Id == _userId))
                db.Users.Add(new User { Id = _userId, GoogleId = $"g-{_userId}", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow });
            db.Boards.Add(new Board { Id = boardId, Name = "Board", OwnerId = _userId, CreatedAt = DateTime.UtcNow });
            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = _userId, Role = BoardRole.Owner });
            db.Columns.Add(new Column { Id = columnId, BoardId = boardId, Name = "Col", Order = 0 });
            db.Cards.Add(new Card { Id = cardId, ColumnId = columnId, Title = "Card", Order = 0, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
        });
        return cardId;
    }

    [Fact]
    public async Task CreateAndListChecklistItems()
    {
        var cardId = SeedCardWithUser();

        var createResponse = await _client.PostAsJsonAsync($"/api/cards/{cardId}/checklist", new CreateChecklistItemRequest("Step 1"));

        createResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var item = await createResponse.Content.ReadJsonAsync<ChecklistItemDto>();
        item!.Title.Should().Be("Step 1");
        item.IsCompleted.Should().BeFalse();
        item.Order.Should().Be(0);

        var listResponse = await _client.GetAsync($"/api/cards/{cardId}/checklist");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await listResponse.Content.ReadJsonAsync<List<ChecklistItemDto>>();
        items.Should().ContainSingle(i => i.Title == "Step 1");
    }

    [Fact]
    public async Task UpdateChecklistItem_TogglesCompletion()
    {
        var cardId = SeedCardWithUser();
        var itemId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.ChecklistItems.Add(new ChecklistItem { Id = itemId, CardId = cardId, Title = "Do it", IsCompleted = false, Order = 0 });
        });

        var response = await _client.PutAsJsonAsync($"/api/checklist/{itemId}", new UpdateChecklistItemRequest("Do it", true));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var item = await response.Content.ReadJsonAsync<ChecklistItemDto>();
        item!.IsCompleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteChecklistItem_ReturnsNoContent()
    {
        var cardId = SeedCardWithUser();
        var itemId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.ChecklistItems.Add(new ChecklistItem { Id = itemId, CardId = cardId, Title = "Doomed", IsCompleted = false, Order = 0 });
        });

        var response = await _client.DeleteAsync($"/api/checklist/{itemId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task CreateCard_WithSwimlaneId_ReturnsSwimlaneId()
    {
        var boardId = Guid.NewGuid();
        var columnId = Guid.NewGuid();
        var swimlaneId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            if (!db.Users.Any(u => u.Id == _userId))
                db.Users.Add(new User { Id = _userId, GoogleId = $"g-{_userId}", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow });
            db.Boards.Add(new Board { Id = boardId, Name = "Board2", OwnerId = _userId, CreatedAt = DateTime.UtcNow });
            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = _userId, Role = BoardRole.Owner });
            db.Columns.Add(new Column { Id = columnId, BoardId = boardId, Name = "Col", Order = 0 });
            db.Swimlanes.Add(new Swimlane { Id = swimlaneId, BoardId = boardId, Name = "Lane", Order = 0 });
        });

        var response = await _client.PostAsJsonAsync($"/api/columns/{columnId}/cards",
            new CreateCardRequest("My Card", null, null, CardPriority.Medium, swimlaneId));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var card = await response.Content.ReadJsonAsync<CardDto>();
        card!.SwimlaneId.Should().Be(swimlaneId);
    }
}
