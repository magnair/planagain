using System.Net;
using System.Net.Http.Json;
using Backend.DTOs;
using Backend.Models;
using FluentAssertions;

namespace Backend.IntegrationTests;

public class SwimlanesApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly HttpClient _client;

    public SwimlanesApiTests(CustomWebApplicationFactory factory)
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
    public async Task CreateAndListSwimlanes()
    {
        var boardId = SeedBoardWithUser();

        var createResponse = await _client.PostAsJsonAsync($"/api/boards/{boardId}/swimlanes", new CreateSwimlaneRequest("Backlog"));

        createResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var swimlane = await createResponse.Content.ReadJsonAsync<SwimlaneDto>();
        swimlane!.Name.Should().Be("Backlog");
        swimlane.Order.Should().Be(0);

        var listResponse = await _client.GetAsync($"/api/boards/{boardId}/swimlanes");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var swimlanes = await listResponse.Content.ReadJsonAsync<List<SwimlaneDto>>();
        swimlanes.Should().ContainSingle(s => s.Name == "Backlog");
    }

    [Fact]
    public async Task UpdateSwimlane_ReturnsUpdated()
    {
        var boardId = SeedBoardWithUser();
        var swimlaneId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.Swimlanes.Add(new Swimlane { Id = swimlaneId, BoardId = boardId, Name = "Old", Order = 0 });
        });

        var response = await _client.PutAsJsonAsync($"/api/swimlanes/{swimlaneId}", new UpdateSwimlaneRequest("New"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var swimlane = await response.Content.ReadJsonAsync<SwimlaneDto>();
        swimlane!.Name.Should().Be("New");
    }

    [Fact]
    public async Task DeleteSwimlane_ReturnsNoContent()
    {
        var boardId = SeedBoardWithUser();
        var swimlaneId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.Swimlanes.Add(new Swimlane { Id = swimlaneId, BoardId = boardId, Name = "Doomed", Order = 0 });
        });

        var response = await _client.DeleteAsync($"/api/swimlanes/{swimlaneId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ReorderSwimlanes_UpdatesOrder()
    {
        var boardId = SeedBoardWithUser();
        var sl1Id = Guid.NewGuid();
        var sl2Id = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.Swimlanes.Add(new Swimlane { Id = sl1Id, BoardId = boardId, Name = "First", Order = 0 });
            db.Swimlanes.Add(new Swimlane { Id = sl2Id, BoardId = boardId, Name = "Second", Order = 1 });
        });

        var response = await _client.PutAsJsonAsync($"/api/boards/{boardId}/swimlanes/reorder", new ReorderSwimlanesRequest(new List<Guid> { sl2Id, sl1Id }));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
