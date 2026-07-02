using System.Net;
using System.Net.Http.Json;
using Backend.DTOs;
using Backend.Models;
using FluentAssertions;

namespace Backend.IntegrationTests;

public class ColumnsApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly HttpClient _client;

    public ColumnsApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateAuthenticatedClient(_userId, "owner@test.com", "Owner");
    }

    private Guid SeedBoardWithUser()
    {
        var boardId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            if (!db.Users.Any(u => u.Id == _userId))
                db.Users.Add(new User { Id = _userId, GoogleId = $"g-{_userId}", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow });
            db.Boards.Add(new Board { Id = boardId, Name = "Board", OwnerId = _userId, CreatedAt = DateTime.UtcNow });
            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = _userId, Role = BoardRole.Owner });
        });
        return boardId;
    }

    [Fact]
    public async Task CreateAndListColumns()
    {
        // Arrange
        var boardId = SeedBoardWithUser();
        var request = new CreateColumnRequest("Todo");

        // Act
        var createResponse = await _client.PostAsJsonAsync($"/api/boards/{boardId}/columns", request);

        // Assert
        createResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var column = await createResponse.Content.ReadJsonAsync<ColumnDto>();
        column!.Name.Should().Be("Todo");

        // Act — list
        var listResponse = await _client.GetAsync($"/api/boards/{boardId}/columns");

        // Assert
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var columns = await listResponse.Content.ReadJsonAsync<List<ColumnDto>>();
        columns.Should().ContainSingle(c => c.Name == "Todo");
    }

    [Fact]
    public async Task UpdateColumn_ReturnsUpdatedColumn()
    {
        // Arrange
        var boardId = SeedBoardWithUser();
        var columnId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.Columns.Add(new Column { Id = columnId, BoardId = boardId, Name = "Old", Order = 0 });
        });
        var request = new UpdateColumnRequest("Updated");

        // Act
        var response = await _client.PutAsJsonAsync($"/api/columns/{columnId}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var column = await response.Content.ReadJsonAsync<ColumnDto>();
        column!.Name.Should().Be("Updated");
    }

    [Fact]
    public async Task DeleteColumn_ReturnsNoContent()
    {
        // Arrange
        var boardId = SeedBoardWithUser();
        var columnId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.Columns.Add(new Column { Id = columnId, BoardId = boardId, Name = "Doomed", Order = 0 });
        });

        // Act
        var response = await _client.DeleteAsync($"/api/columns/{columnId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
