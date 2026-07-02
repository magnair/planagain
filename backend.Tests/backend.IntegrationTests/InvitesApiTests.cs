using System.Net;
using System.Net.Http.Json;
using Backend.DTOs;
using Backend.Models;
using FluentAssertions;

namespace Backend.IntegrationTests;

public class InvitesApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly Guid _ownerId = Guid.NewGuid();
    private readonly HttpClient _ownerClient;

    public InvitesApiTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _ownerClient = _factory.CreateAuthenticatedClient(_ownerId, "owner@test.com", "Owner");
    }

    private Guid SeedBoardWithOwner()
    {
        var boardId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            if (!db.Users.Any(u => u.Id == _ownerId))
                db.Users.Add(new User { Id = _ownerId, GoogleId = $"g-{_ownerId}", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow });
            db.Boards.Add(new Board { Id = boardId, Name = "Board", OwnerId = _ownerId, CreatedAt = DateTime.UtcNow });
            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = _ownerId, Role = BoardRole.Owner });
        });
        return boardId;
    }

    [Fact]
    public async Task CreateAndListInvites()
    {
        // Arrange
        var boardId = SeedBoardWithOwner();
        var request = new CreateInviteRequest(BoardRole.Editor);

        // Act
        var createResponse = await _ownerClient.PostAsJsonAsync($"/api/boards/{boardId}/invites", request);

        // Assert
        createResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var invite = await createResponse.Content.ReadJsonAsync<BoardInviteDto>();
        invite!.Code.Should().HaveLength(8);

        // Act — list
        var listResponse = await _ownerClient.GetAsync($"/api/boards/{boardId}/invites");

        // Assert
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var invites = await listResponse.Content.ReadJsonAsync<List<BoardInviteDto>>();
        invites.Should().ContainSingle(i => i.Code == invite.Code);
    }

    [Fact]
    public async Task RedeemInvite_NewUser_AddsMember()
    {
        // Arrange
        var boardId = SeedBoardWithOwner();
        var inviteCode = "TESTCODE";
        _factory.SeedDatabase(db =>
        {
            db.BoardInvites.Add(new BoardInvite
            {
                Id = Guid.NewGuid(), Code = inviteCode, BoardId = boardId,
                Role = BoardRole.Editor, CreatedById = _ownerId, CreatedAt = DateTime.UtcNow
            });
        });

        var newUserId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.Users.Add(new User { Id = newUserId, GoogleId = $"g-{newUserId}", Email = "new@test.com", Name = "New User", CreatedAt = DateTime.UtcNow });
        });
        var newUserClient = _factory.CreateAuthenticatedClient(newUserId, "new@test.com", "New User");
        var request = new RedeemInviteRequest(inviteCode);

        // Act
        var response = await newUserClient.PostAsJsonAsync("/api/invites/redeem", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var board = await response.Content.ReadJsonAsync<BoardDto>();
        board!.Id.Should().Be(boardId);
        board.UserRole.Should().Be(BoardRole.Editor);
    }

    [Fact]
    public async Task RevokeInvite_AsOwner_ReturnsNoContent()
    {
        // Arrange
        var boardId = SeedBoardWithOwner();
        var inviteId = Guid.NewGuid();
        _factory.SeedDatabase(db =>
        {
            db.BoardInvites.Add(new BoardInvite
            {
                Id = inviteId, Code = "REVOKEME", BoardId = boardId,
                Role = BoardRole.Viewer, CreatedById = _ownerId, CreatedAt = DateTime.UtcNow
            });
        });

        // Act
        var response = await _ownerClient.DeleteAsync($"/api/boards/{boardId}/invites/{inviteId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task RedeemInvite_InvalidCode_ReturnsBadRequest()
    {
        // Arrange
        var request = new RedeemInviteRequest("INVALID!");

        // Act
        var response = await _ownerClient.PostAsJsonAsync("/api/invites/redeem", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
