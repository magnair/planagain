using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;

namespace Backend.UnitTests.Services;

public class BoardInviteServiceTests
{
    private readonly KanbanDbContext _db;
    private readonly BoardInviteService _sut;

    public BoardInviteServiceTests()
    {
        _db = DbContextFactory.Create();
        _sut = new BoardInviteService(_db);
    }

    private async Task<(User owner, Board board)> SeedBoardWithOwner()
    {
        var owner = new User { Id = Guid.NewGuid(), GoogleId = "g-owner", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow };
        var board = new Board { Id = Guid.NewGuid(), Name = "Board", OwnerId = owner.Id, CreatedAt = DateTime.UtcNow };
        _db.Users.Add(owner);
        _db.Boards.Add(board);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = owner.Id, Role = BoardRole.Owner });
        await _db.SaveChangesAsync();
        return (owner, board);
    }

    [Fact]
    public async Task CreateInviteAsync_AsOwner_CreatesInviteWithCode()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var request = new CreateInviteRequest(BoardRole.Editor);

        // Act
        var result = await _sut.CreateInviteAsync(board.Id, request, owner.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Code.Should().HaveLength(8);
        result.Role.Should().Be(BoardRole.Editor);
        _db.BoardInvites.Should().HaveCount(1);
    }

    [Fact]
    public async Task CreateInviteAsync_AsNonOwner_ReturnsNull()
    {
        // Arrange
        var (_, board) = await SeedBoardWithOwner();
        var nonOwner = new User { Id = Guid.NewGuid(), GoogleId = "g-non", Email = "non@test.com", Name = "Non", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(nonOwner);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = nonOwner.Id, Role = BoardRole.Editor });
        await _db.SaveChangesAsync();
        var request = new CreateInviteRequest(BoardRole.Viewer);

        // Act
        var result = await _sut.CreateInviteAsync(board.Id, request, nonOwner.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetInvitesAsync_AsOwner_ReturnsInvites()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        _db.BoardInvites.Add(new BoardInvite
        {
            Id = Guid.NewGuid(), Code = "ABCD1234", BoardId = board.Id,
            Role = BoardRole.Editor, CreatedById = owner.Id, CreatedAt = DateTime.UtcNow
        });
        _db.BoardInvites.Add(new BoardInvite
        {
            Id = Guid.NewGuid(), Code = "EFGH5678", BoardId = board.Id,
            Role = BoardRole.Viewer, CreatedById = owner.Id, CreatedAt = DateTime.UtcNow.AddMinutes(1)
        });
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.GetInvitesAsync(board.Id, owner.Id);

        // Assert
        result.Should().HaveCount(2);
        result[0].Code.Should().Be("EFGH5678"); // newest first
    }

    [Fact]
    public async Task GetInvitesAsync_AsNonOwner_ReturnsEmptyList()
    {
        // Arrange
        var (_, board) = await SeedBoardWithOwner();
        var nonOwner = new User { Id = Guid.NewGuid(), GoogleId = "g-non", Email = "non@test.com", Name = "Non", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(nonOwner);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.GetInvitesAsync(board.Id, nonOwner.Id);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task RevokeInviteAsync_AsOwner_RevokesAndReturnsTrue()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var invite = new BoardInvite
        {
            Id = Guid.NewGuid(), Code = "ABCD1234", BoardId = board.Id,
            Role = BoardRole.Editor, CreatedById = owner.Id, CreatedAt = DateTime.UtcNow
        };
        _db.BoardInvites.Add(invite);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.RevokeInviteAsync(invite.Id, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.BoardInvites.Should().BeEmpty();
    }

    [Fact]
    public async Task RevokeInviteAsync_AsNonOwner_ReturnsFalse()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var nonOwner = new User { Id = Guid.NewGuid(), GoogleId = "g-non", Email = "non@test.com", Name = "Non", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(nonOwner);
        var invite = new BoardInvite
        {
            Id = Guid.NewGuid(), Code = "ABCD1234", BoardId = board.Id,
            Role = BoardRole.Editor, CreatedById = owner.Id, CreatedAt = DateTime.UtcNow
        };
        _db.BoardInvites.Add(invite);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.RevokeInviteAsync(invite.Id, nonOwner.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task RedeemInviteAsync_ValidCode_AddsMemberAndReturnsBoard()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var invite = new BoardInvite
        {
            Id = Guid.NewGuid(), Code = "ABCD1234", BoardId = board.Id,
            Role = BoardRole.Editor, CreatedById = owner.Id, CreatedAt = DateTime.UtcNow
        };
        _db.BoardInvites.Add(invite);
        var newUser = new User { Id = Guid.NewGuid(), GoogleId = "g-new", Email = "new@test.com", Name = "New", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(newUser);
        await _db.SaveChangesAsync();
        var request = new RedeemInviteRequest("abcd1234"); // lowercase to test case-insensitive

        // Act
        var result = await _sut.RedeemInviteAsync(request, newUser.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(board.Id);
        result.UserRole.Should().Be(BoardRole.Editor);
        _db.BoardMembers.Should().Contain(m => m.UserId == newUser.Id && m.BoardId == board.Id);
    }

    [Fact]
    public async Task RedeemInviteAsync_AlreadyMember_ReturnsBoardWithoutDuplicate()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var invite = new BoardInvite
        {
            Id = Guid.NewGuid(), Code = "ABCD1234", BoardId = board.Id,
            Role = BoardRole.Editor, CreatedById = owner.Id, CreatedAt = DateTime.UtcNow
        };
        _db.BoardInvites.Add(invite);
        await _db.SaveChangesAsync();
        var request = new RedeemInviteRequest("ABCD1234");

        // Act
        var result = await _sut.RedeemInviteAsync(request, owner.Id);

        // Assert
        result.Should().NotBeNull();
        result!.UserRole.Should().Be(BoardRole.Owner);
        _db.BoardMembers.Count(m => m.UserId == owner.Id && m.BoardId == board.Id).Should().Be(1);
    }

    [Fact]
    public async Task RedeemInviteAsync_InvalidCode_ReturnsNull()
    {
        // Arrange
        var request = new RedeemInviteRequest("INVALID!");

        // Act
        var result = await _sut.RedeemInviteAsync(request, Guid.NewGuid());

        // Assert
        result.Should().BeNull();
    }
}
