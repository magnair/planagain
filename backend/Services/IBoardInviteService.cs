using Backend.DTOs;

namespace Backend.Services;

public interface IBoardInviteService
{
    Task<BoardInviteDto?> CreateInviteAsync(Guid boardId, CreateInviteRequest request, Guid userId);
    Task<List<BoardInviteDto>> GetInvitesAsync(Guid boardId, Guid userId);
    Task<bool> RevokeInviteAsync(Guid inviteId, Guid userId);
    Task<BoardDto?> RedeemInviteAsync(RedeemInviteRequest request, Guid userId);
}
