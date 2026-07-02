using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Backend.Services;
using Backend.UnitTests.Helpers;
using FluentAssertions;

namespace Backend.UnitTests.Services;

public class BoardServiceTests
{
    private readonly KanbanDbContext _db;
    private readonly BoardService _sut;

    public BoardServiceTests()
    {
        _db = DbContextFactory.Create();
        _sut = new BoardService(_db);
    }

    private async Task<(User owner, Board board)> SeedBoardWithOwner()
    {
        var owner = new User { Id = Guid.NewGuid(), GoogleId = "g-owner", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow };
        var board = new Board { Id = Guid.NewGuid(), Name = "Test Board", OwnerId = owner.Id, CreatedAt = DateTime.UtcNow };
        var membership = new BoardMember { BoardId = board.Id, UserId = owner.Id, Role = BoardRole.Owner };

        _db.Users.Add(owner);
        _db.Boards.Add(board);
        _db.BoardMembers.Add(membership);
        await _db.SaveChangesAsync();
        return (owner, board);
    }

    [Fact]
    public async Task GetBoardsForUserAsync_ReturnsOnlyAccessibleBoards()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var otherUser = new User { Id = Guid.NewGuid(), GoogleId = "g-other", Email = "other@test.com", Name = "Other", CreatedAt = DateTime.UtcNow };
        var otherBoard = new Board { Id = Guid.NewGuid(), Name = "Other Board", OwnerId = otherUser.Id, CreatedAt = DateTime.UtcNow };
        _db.Users.Add(otherUser);
        _db.Boards.Add(otherBoard);
        _db.BoardMembers.Add(new BoardMember { BoardId = otherBoard.Id, UserId = otherUser.Id, Role = BoardRole.Owner });
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.GetBoardsForUserAsync(owner.Id);

        // Assert
        result.Should().HaveCount(1);
        result[0].Id.Should().Be(board.Id);
    }

    [Fact]
    public async Task GetBoardByIdAsync_WithAccess_ReturnsBoard()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();

        // Act
        var result = await _sut.GetBoardByIdAsync(board.Id, owner.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(board.Id);
        result.Name.Should().Be("Test Board");
    }

    [Fact]
    public async Task GetBoardByIdAsync_WithoutAccess_ReturnsNull()
    {
        // Arrange
        var (_, board) = await SeedBoardWithOwner();
        var stranger = new User { Id = Guid.NewGuid(), GoogleId = "g-stranger", Email = "stranger@test.com", Name = "Stranger", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(stranger);
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.GetBoardByIdAsync(board.Id, stranger.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateBoardAsync_CreatesWithOwnerMembership()
    {
        // Arrange
        var owner = new User { Id = Guid.NewGuid(), GoogleId = "g-owner", Email = "owner@test.com", Name = "Owner", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(owner);
        await _db.SaveChangesAsync();
        var request = new CreateBoardRequest("New Board", "A description");

        // Act
        var result = await _sut.CreateBoardAsync(request, owner.Id);

        // Assert
        result.Name.Should().Be("New Board");
        result.Description.Should().Be("A description");
        result.UserRole.Should().Be(BoardRole.Owner);
        result.MemberCount.Should().Be(1);
        _db.BoardMembers.Should().ContainSingle(m => m.UserId == owner.Id && m.Role == BoardRole.Owner);
    }

    [Fact]
    public async Task UpdateBoardAsync_AsOwner_UpdatesBoard()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var request = new UpdateBoardRequest("Updated Name", "Updated Desc");

        // Act
        var result = await _sut.UpdateBoardAsync(board.Id, request, owner.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Updated Name");
        result.Description.Should().Be("Updated Desc");
    }

    [Fact]
    public async Task UpdateBoardAsync_AsViewer_ReturnsNull()
    {
        // Arrange
        var (_, board) = await SeedBoardWithOwner();
        var viewer = new User { Id = Guid.NewGuid(), GoogleId = "g-viewer", Email = "viewer@test.com", Name = "Viewer", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(viewer);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = viewer.Id, Role = BoardRole.Viewer });
        await _db.SaveChangesAsync();
        var request = new UpdateBoardRequest("Hacked Name", null);

        // Act
        var result = await _sut.UpdateBoardAsync(board.Id, request, viewer.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task DeleteBoardAsync_AsOwner_DeletesBoard()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();

        // Act
        var result = await _sut.DeleteBoardAsync(board.Id, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.Boards.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteBoardAsync_AsNonOwner_ReturnsFalse()
    {
        // Arrange
        var (_, board) = await SeedBoardWithOwner();
        var editor = new User { Id = Guid.NewGuid(), GoogleId = "g-editor", Email = "editor@test.com", Name = "Editor", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(editor);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = editor.Id, Role = BoardRole.Editor });
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.DeleteBoardAsync(board.Id, editor.Id);

        // Assert
        result.Should().BeFalse();
        _db.Boards.Should().HaveCount(1);
    }

    [Fact]
    public async Task AddMemberAsync_AsOwner_AddsMember()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var newUser = new User { Id = Guid.NewGuid(), GoogleId = "g-new", Email = "new@test.com", Name = "New User", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(newUser);
        await _db.SaveChangesAsync();
        var request = new AddMemberRequest("new@test.com", BoardRole.Editor);

        // Act
        var result = await _sut.AddMemberAsync(board.Id, request, owner.Id);

        // Assert
        result.Should().NotBeNull();
        result!.UserId.Should().Be(newUser.Id);
        result.Role.Should().Be(BoardRole.Editor);
    }

    [Fact]
    public async Task AddMemberAsync_AsNonOwner_ReturnsNull()
    {
        // Arrange
        var (_, board) = await SeedBoardWithOwner();
        var editor = new User { Id = Guid.NewGuid(), GoogleId = "g-editor", Email = "editor@test.com", Name = "Editor", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(editor);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = editor.Id, Role = BoardRole.Editor });
        await _db.SaveChangesAsync();
        var request = new AddMemberRequest("someone@test.com", BoardRole.Viewer);

        // Act
        var result = await _sut.AddMemberAsync(board.Id, request, editor.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task AddMemberAsync_UserAlreadyMember_ReturnsNull()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var request = new AddMemberRequest("owner@test.com", BoardRole.Editor);

        // Act
        var result = await _sut.AddMemberAsync(board.Id, request, owner.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task AddMemberAsync_UserNotFound_ReturnsNull()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var request = new AddMemberRequest("nonexistent@test.com", BoardRole.Editor);

        // Act
        var result = await _sut.AddMemberAsync(board.Id, request, owner.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateMemberRoleAsync_AsOwner_UpdatesRole()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var member = new User { Id = Guid.NewGuid(), GoogleId = "g-member", Email = "member@test.com", Name = "Member", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(member);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = member.Id, Role = BoardRole.Viewer });
        await _db.SaveChangesAsync();
        var request = new UpdateMemberRoleRequest(BoardRole.Editor);

        // Act
        var result = await _sut.UpdateMemberRoleAsync(board.Id, member.Id, request, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.BoardMembers.First(m => m.UserId == member.Id).Role.Should().Be(BoardRole.Editor);
    }

    [Fact]
    public async Task UpdateMemberRoleAsync_SelfUpdate_ReturnsFalse()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var request = new UpdateMemberRoleRequest(BoardRole.Viewer);

        // Act
        var result = await _sut.UpdateMemberRoleAsync(board.Id, owner.Id, request, owner.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task RemoveMemberAsync_AsOwner_RemovesMember()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var member = new User { Id = Guid.NewGuid(), GoogleId = "g-member", Email = "member@test.com", Name = "Member", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(member);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = member.Id, Role = BoardRole.Editor });
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.RemoveMemberAsync(board.Id, member.Id, owner.Id);

        // Assert
        result.Should().BeTrue();
        _db.BoardMembers.Should().NotContain(m => m.UserId == member.Id);
    }

    [Fact]
    public async Task RemoveMemberAsync_OwnerRemovesSelf_ReturnsFalse()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();

        // Act
        var result = await _sut.RemoveMemberAsync(board.Id, owner.Id, owner.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task RemoveMemberAsync_MemberRemovesSelf_ReturnsTrue()
    {
        // Arrange
        var (_, board) = await SeedBoardWithOwner();
        var member = new User { Id = Guid.NewGuid(), GoogleId = "g-member", Email = "member@test.com", Name = "Member", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(member);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = member.Id, Role = BoardRole.Editor });
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.RemoveMemberAsync(board.Id, member.Id, member.Id);

        // Assert
        result.Should().BeTrue();
        _db.BoardMembers.Should().NotContain(m => m.UserId == member.Id);
    }

    [Fact]
    public async Task GetMembersAsync_WithAccess_ReturnsMembers()
    {
        // Arrange
        var (owner, board) = await SeedBoardWithOwner();
        var member = new User { Id = Guid.NewGuid(), GoogleId = "g-member", Email = "member@test.com", Name = "Member", CreatedAt = DateTime.UtcNow };
        _db.Users.Add(member);
        _db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = member.Id, Role = BoardRole.Editor });
        await _db.SaveChangesAsync();

        // Act
        var result = await _sut.GetMembersAsync(board.Id, owner.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(m => m.UserId == owner.Id);
        result.Should().Contain(m => m.UserId == member.Id && m.Role == BoardRole.Editor);
    }

    [Fact]
    public async Task GetMembersAsync_WithoutAccess_ReturnsEmptyList()
    {
        // Arrange
        var (_, board) = await SeedBoardWithOwner();
        var strangerId = Guid.NewGuid();

        // Act
        var result = await _sut.GetMembersAsync(board.Id, strangerId);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetMembersAsync_BoardNotFound_ReturnsEmptyList()
    {
        // Arrange
        var nonExistentBoardId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        // Act
        var result = await _sut.GetMembersAsync(nonExistentBoardId, userId);

        // Assert
        result.Should().BeEmpty();
    }
}
