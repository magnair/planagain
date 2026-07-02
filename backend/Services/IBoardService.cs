using Backend.DTOs;
using Backend.Models;

namespace Backend.Services;

public interface IBoardService
{
    Task<List<BoardDto>> GetBoardsForUserAsync(Guid userId);
    Task<BoardDto?> GetBoardByIdAsync(Guid boardId, Guid userId);
    Task<BoardDto> CreateBoardAsync(CreateBoardRequest request, Guid userId);
    Task<BoardDto?> UpdateBoardAsync(Guid boardId, UpdateBoardRequest request, Guid userId);
    Task<bool> DeleteBoardAsync(Guid boardId, Guid userId);
    Task<List<BoardMemberDto>> GetMembersAsync(Guid boardId, Guid userId);
    Task<BoardMemberDto?> AddMemberAsync(Guid boardId, AddMemberRequest request, Guid userId);
    Task<bool> UpdateMemberRoleAsync(Guid boardId, Guid memberId, UpdateMemberRoleRequest request, Guid userId);
    Task<bool> RemoveMemberAsync(Guid boardId, Guid memberId, Guid userId);
}
