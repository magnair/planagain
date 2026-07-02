using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

public class BoardService(KanbanDbContext db) : IBoardService
{
    public async Task<List<BoardDto>> GetBoardsForUserAsync(Guid userId)
    {
        return await db.Boards
            .Where(b => b.OwnerId == userId || b.Members.Any(m => m.UserId == userId))
            .Include(b => b.Owner)
            .Include(b => b.Members)
            .Select(b => ToDto(b, userId))
            .ToListAsync();
    }

    public async Task<BoardDto?> GetBoardByIdAsync(Guid boardId, Guid userId)
    {
        var board = await db.Boards
            .Include(b => b.Owner)
            .Include(b => b.Members)
            .FirstOrDefaultAsync(b => b.Id == boardId);

        if (board is null || !HasAccess(board, userId)) return null;
        return ToDto(board, userId);
    }

    public async Task<BoardDto> CreateBoardAsync(CreateBoardRequest request, Guid userId)
    {
        var board = new Board
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            OwnerId = userId,
            CreatedAt = DateTime.UtcNow
        };

        db.Boards.Add(board);
        db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = userId, Role = BoardRole.Owner });
        await db.SaveChangesAsync();

        await db.Entry(board).Reference(b => b.Owner).LoadAsync();
        await db.Entry(board).Collection(b => b.Members).LoadAsync();
        return ToDto(board, userId);
    }

    public async Task<BoardDto?> UpdateBoardAsync(Guid boardId, UpdateBoardRequest request, Guid userId)
    {
        var board = await db.Boards
            .Include(b => b.Owner)
            .Include(b => b.Members)
            .FirstOrDefaultAsync(b => b.Id == boardId);

        if (board is null || !IsEditorOrOwner(board, userId)) return null;

        board.Name = request.Name;
        board.Description = request.Description;
        await db.SaveChangesAsync();
        return ToDto(board, userId);
    }

    public async Task<bool> DeleteBoardAsync(Guid boardId, Guid userId)
    {
        var board = await db.Boards.FirstOrDefaultAsync(b => b.Id == boardId && b.OwnerId == userId);
        if (board is null) return false;
        db.Boards.Remove(board);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<List<BoardMemberDto>> GetMembersAsync(Guid boardId, Guid userId)
    {
        var board = await db.Boards.Include(b => b.Members).FirstOrDefaultAsync(b => b.Id == boardId);
        if (board is null || !HasAccess(board, userId)) return [];

        return await db.BoardMembers
            .Where(bm => bm.BoardId == boardId)
            .Include(bm => bm.User)
            .Select(bm => new BoardMemberDto(bm.UserId, bm.User.Name, bm.User.Email, bm.User.AvatarUrl, bm.Role))
            .ToListAsync();
    }

    public async Task<BoardMemberDto?> AddMemberAsync(Guid boardId, AddMemberRequest request, Guid userId)
    {
        var board = await db.Boards.Include(b => b.Members).FirstOrDefaultAsync(b => b.Id == boardId);
        if (board is null || board.OwnerId != userId) return null;

        var targetUser = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        if (targetUser is null) return null;

        if (board.Members.Any(m => m.UserId == targetUser.Id)) return null;

        var member = new BoardMember { BoardId = boardId, UserId = targetUser.Id, Role = request.Role };
        db.BoardMembers.Add(member);
        await db.SaveChangesAsync();

        return new BoardMemberDto(targetUser.Id, targetUser.Name, targetUser.Email, targetUser.AvatarUrl, member.Role);
    }

    public async Task<bool> UpdateMemberRoleAsync(Guid boardId, Guid memberId, UpdateMemberRoleRequest request, Guid userId)
    {
        var board = await db.Boards.FirstOrDefaultAsync(b => b.Id == boardId && b.OwnerId == userId);
        if (board is null || memberId == userId) return false;

        var member = await db.BoardMembers.FirstOrDefaultAsync(bm => bm.BoardId == boardId && bm.UserId == memberId);
        if (member is null) return false;

        member.Role = request.Role;
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveMemberAsync(Guid boardId, Guid memberId, Guid userId)
    {
        var board = await db.Boards.FirstOrDefaultAsync(b => b.Id == boardId);
        if (board is null) return false;

        // Owner can remove anyone except themselves; members can only remove themselves
        if (board.OwnerId != userId && memberId != userId) return false;
        if (board.OwnerId == memberId) return false;

        var member = await db.BoardMembers.FirstOrDefaultAsync(bm => bm.BoardId == boardId && bm.UserId == memberId);
        if (member is null) return false;

        db.BoardMembers.Remove(member);
        await db.SaveChangesAsync();
        return true;
    }

    private static bool HasAccess(Board board, Guid userId) =>
        board.OwnerId == userId || board.Members.Any(m => m.UserId == userId);

    private static bool IsEditorOrOwner(Board board, Guid userId) =>
        board.OwnerId == userId ||
        board.Members.Any(m => m.UserId == userId && m.Role is BoardRole.Owner or BoardRole.Editor);

    private static BoardDto ToDto(Board board, Guid userId)
    {
        var userRole = board.Members.FirstOrDefault(m => m.UserId == userId)?.Role ?? BoardRole.Viewer;
        var owner = new UserDto(board.Owner.Id, board.Owner.Email, board.Owner.Name, board.Owner.AvatarUrl);
        return new BoardDto(board.Id, board.Name, board.Description, owner, userRole, board.CreatedAt, board.Members.Count);
    }
}
