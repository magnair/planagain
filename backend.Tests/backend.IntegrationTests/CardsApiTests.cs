using System.Net;
using System.Net.Http.Json;
using Backend.DTOs;
using Backend.Models;
using FluentAssertions;

namespace Backend.IntegrationTests;

public class CardsApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly HttpClient _client;

    public CardsApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateAuthenticatedClient(_userId, "owner@test.com", "Owner");
    }

    private (Guid boardId, Guid columnId) SeedBoardWithColumn()
    {
        var boardId = Guid.NewGuid();
        var columnId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            if (!db.Users.Any(u => u.Id == _userId))
                db.Users.Add(new User { Id = _userId, GoogleId = $"g-{_userId}", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow });
            db.Boards.Add(new Board { Id = boardId, Name = "Board", OwnerId = _userId, CreatedAt = DateTime.UtcNow });
            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = _userId, Role = BoardRole.Owner });
            db.Columns.Add(new Column { Id = columnId, BoardId = boardId, Name = "Todo", Order = 0 });
        });
        return (boardId, columnId);
    }

    [Fact]
    public async Task CreateAndListCards()
    {
        // Arrange
        var (_, columnId) = SeedBoardWithColumn();
        var request = new CreateCardRequest("Test Card", "A description", null, CardPriority.High);

        // Act
        var createResponse = await _client.PostAsJsonAsync($"/api/columns/{columnId}/cards", request);

        // Assert
        createResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var card = await createResponse.Content.ReadJsonAsync<CardDto>();
        card!.Title.Should().Be("Test Card");
        card.Priority.Should().Be(CardPriority.High);

        // Act — list
        var listResponse = await _client.GetAsync($"/api/columns/{columnId}/cards");

        // Assert
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var cards = await listResponse.Content.ReadJsonAsync<List<CardDto>>();
        cards.Should().ContainSingle(c => c.Title == "Test Card");
    }

    [Fact]
    public async Task UpdateCard_ReturnsUpdatedCard()
    {
        // Arrange
        var (_, columnId) = SeedBoardWithColumn();
        var cardId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.Cards.Add(new Card
            {
                Id = cardId, ColumnId = columnId, Title = "Old", Order = 0,
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            });
        });
        var request = new UpdateCardRequest("Updated", "New desc", null, CardPriority.Critical);

        // Act
        var response = await _client.PutAsJsonAsync($"/api/cards/{cardId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var card = await response.Content.ReadJsonAsync<CardDto>();
        card!.Title.Should().Be("Updated");
    }

    [Fact]
    public async Task MoveCard_BetweenColumns()
    {
        // Arrange
        var (boardId, sourceColumnId) = SeedBoardWithColumn();
        var targetColumnId = Guid.NewGuid();
        var cardId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.Columns.Add(new Column { Id = targetColumnId, BoardId = boardId, Name = "Done", Order = 1 });
            db.Cards.Add(new Card
            {
                Id = cardId, ColumnId = sourceColumnId, Title = "Moving", Order = 0,
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            });
        });
        var request = new MoveCardRequest(targetColumnId, 0);

        // Act
        var response = await _client.PostAsJsonAsync($"/api/cards/{cardId}/move", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var card = await response.Content.ReadJsonAsync<CardDto>();
        card!.ColumnId.Should().Be(targetColumnId);
    }

    [Fact]
    public async Task CreateLabelAndAddToCard()
    {
        // Arrange
        var (boardId, columnId) = SeedBoardWithColumn();
        var cardId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.Cards.Add(new Card
            {
                Id = cardId, ColumnId = columnId, Title = "Card", Order = 0,
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            });
        });
        var labelRequest = new CreateLabelRequest("Bug", "#FF0000");

        // Act — create label
        var labelResponse = await _client.PostAsJsonAsync($"/api/boards/{boardId}/labels", labelRequest);

        // Assert
        labelResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var label = await labelResponse.Content.ReadJsonAsync<LabelDto>();
        label!.Name.Should().Be("Bug");

        // Act — add label to card
        var addResponse = await _client.PostAsync($"/api/cards/{cardId}/labels/{label.Id}", null);

        // Assert
        addResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task DeleteCard_ReturnsNoContent()
    {
        // Arrange
        var (_, columnId) = SeedBoardWithColumn();
        var cardId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.Cards.Add(new Card
            {
                Id = cardId, ColumnId = columnId, Title = "Doomed", Order = 0,
                CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            });
        });

        // Act
        var response = await _client.DeleteAsync($"/api/cards/{cardId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
