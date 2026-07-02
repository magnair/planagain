using Backend.DTOs;

namespace Backend.Services;

public interface IColumnService
{
    Task<List<ColumnDto>> GetColumnsAsync(Guid boardId, Guid userId);
    Task<ColumnDto?> CreateColumnAsync(Guid boardId, CreateColumnRequest request, Guid userId);
    Task<ColumnDto?> UpdateColumnAsync(Guid columnId, UpdateColumnRequest request, Guid userId);
    Task<bool> DeleteColumnAsync(Guid columnId, Guid userId);
    Task<bool> ReorderColumnsAsync(Guid boardId, ReorderColumnsRequest request, Guid userId);
}
