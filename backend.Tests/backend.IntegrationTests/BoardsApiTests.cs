using System.Net;
using System.Net.Http.Json;
using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.IntegrationTests;

public class BoardsApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly HttpClient _client;

    public BoardsApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateAuthenticatedClient(_userId, "owner@test.com", "Owner");
    }

    [Fact]
    public async Task CreateAndGetBoard_FullLifecycle()
    {
        // Arrange
        _factory.SeedDatabase(db =>
        {
            db.Users.Add(new User { Id = _userId, GoogleId = "g-1", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow });
        });
        var createRequest = new CreateBoardRequest("Integration Board", "Test description");

        // Act
        var createResponse = await _client.PostAsJsonAsync("/api/boards", createRequest);

        // Assert
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var board = await createResponse.Content.ReadJsonAsync<BoardDto>();
        board.Should().NotBeNull();
        board!.Name.Should().Be("Integration Board");

        // Act — Get the created board
        var getResponse = await _client.GetAsync($"/api/boards/{board.Id}");

        // Assert
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await getResponse.Content.ReadJsonAsync<BoardDto>();
        fetched!.Id.Should().Be(board.Id);
    }

    [Fact]
    public async Task GetBoards_Unauthenticated_ReturnsUnauthorized()
    {
        // Arrange
        var client = _factory.CreateClient(); // no auth headers

        // Act
        var response = await client.GetAsync("/api/boards");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateBoard_ReturnsUpdatedBoard()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            if (!db.Users.Any(u => u.Id == _userId))
                db.Users.Add(new User { Id = _userId, GoogleId = "g-u", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow });
            db.Boards.Add(new Board { Id = boardId, Name = "Old Name", OwnerId = _userId, CreatedAt = DateTime.UtcNow });
            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = _userId, Role = BoardRole.Owner });
        });
        var updateRequest = new UpdateBoardRequest("New Name", "New Desc");

        // Act
        var response = await _client.PutAsJsonAsync($"/api/boards/{boardId}", updateRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var board = await response.Content.ReadJsonAsync<BoardDto>();
        board!.Name.Should().Be("New Name");
    }

    [Fact]
    public async Task DeleteBoard_ReturnsNoContent()
    {
        // Arrange
        var boardId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            if (!db.Users.Any(u => u.Id == _userId))
                db.Users.Add(new User { Id = _userId, GoogleId = "g-del", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow });
            db.Boards.Add(new Board { Id = boardId, Name = "Doomed", OwnerId = _userId, CreatedAt = DateTime.UtcNow });
            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = _userId, Role = BoardRole.Owner });
        });

        // Act
        var response = await _client.DeleteAsync($"/api/boards/{boardId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
