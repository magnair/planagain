using Backend.DTOs;

namespace Backend.Services;

public interface IChecklistService
{
    Task<List<ChecklistItemDto>> GetItemsAsync(Guid cardId, Guid userId);
    Task<ChecklistItemDto?> CreateItemAsync(Guid cardId, CreateChecklistItemRequest request, Guid userId);
    Task<ChecklistItemDto?> UpdateItemAsync(Guid itemId, UpdateChecklistItemRequest request, Guid userId);
    Task<bool> DeleteItemAsync(Guid itemId, Guid userId);
}
