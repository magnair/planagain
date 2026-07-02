using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

public class BoardInviteService(KanbanDbContext db) : IBoardInviteService
{
    private const string Chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public async Task<BoardInviteDto?> CreateInviteAsync(Guid boardId, CreateInviteRequest request, Guid userId)
    {
        var board = await db.Boards.FirstOrDefaultAsync(b => b.Id == boardId);
        if (board is null || board.OwnerId != userId) return null;

        var invite = new BoardInvite
        {
            Id = Guid.NewGuid(),
            Code = GenerateCode(),
            BoardId = boardId,
            Role = request.Role,
            CreatedById = userId,
            CreatedAt = DateTime.UtcNow
        };

        db.BoardInvites.Add(invite);
        await db.SaveChangesAsync();
        return new BoardInviteDto(invite.Id, invite.Code, invite.Role, invite.CreatedAt);
    }

    public async Task<List<BoardInviteDto>> GetInvitesAsync(Guid boardId, Guid userId)
    {
        var board = await db.Boards.FirstOrDefaultAsync(b => b.Id == boardId);
        if (board is null || board.OwnerId != userId) return [];

        return await db.BoardInvites
            .Where(i => i.BoardId == boardId)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new BoardInviteDto(i.Id, i.Code, i.Role, i.CreatedAt))
            .ToListAsync();
    }

    public async Task<bool> RevokeInviteAsync(Guid inviteId, Guid userId)
    {
        var invite = await db.BoardInvites
            .Include(i => i.Board)
            .FirstOrDefaultAsync(i => i.Id == inviteId);

        if (invite is null || invite.Board.OwnerId != userId) return false;

        db.BoardInvites.Remove(invite);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<BoardDto?> RedeemInviteAsync(RedeemInviteRequest request, Guid userId)
    {
        var code = request.Code.ToUpperInvariant();
        var invite = await db.BoardInvites
            .Include(i => i.Board).ThenInclude(b => b.Owner)
            .Include(i => i.Board).ThenInclude(b => b.Members)
            .FirstOrDefaultAsync(i => i.Code == code);

        if (invite is null) return null;

        var board = invite.Board;

        if (board.Members.Any(m => m.UserId == userId))
        {
            var existingRole = board.Members.First(m => m.UserId == userId).Role;
            return ToDto(board, userId, existingRole);
        }

        db.BoardMembers.Add(new BoardMember { BoardId = board.Id, UserId = userId, Role = invite.Role });
        await db.SaveChangesAsync();
        await db.Entry(board).Collection(b => b.Members).LoadAsync();

        return ToDto(board, userId, invite.Role);
    }

    private static BoardDto ToDto(Board board, Guid userId, BoardRole role)
    {
        var owner = new UserDto(board.Owner.Id, board.Owner.Email, board.Owner.Name, board.Owner.AvatarUrl);
        return new BoardDto(board.Id, board.Name, board.Description, owner, role, board.CreatedAt, board.Members.Count);
    }

    private static string GenerateCode() =>
        new(Enumerable.Range(0, 8).Select(_ => Chars[Random.Shared.Next(Chars.Length)]).ToArray());
}
