using Backend.DTOs;

namespace Backend.Services;

public interface ISwimlaneService
{
    Task<List<SwimlaneDto>> GetSwimlanesAsync(Guid boardId, Guid userId);
    Task<SwimlaneDto?> CreateSwimlaneAsync(Guid boardId, CreateSwimlaneRequest request, Guid userId);
    Task<SwimlaneDto?> UpdateSwimlaneAsync(Guid swimlaneId, UpdateSwimlaneRequest request, Guid userId);
    Task<bool> DeleteSwimlaneAsync(Guid swimlaneId, Guid userId);
    Task<bool> ReorderSwimlanesAsync(Guid boardId, ReorderSwimlanesRequest request, Guid userId);
}
