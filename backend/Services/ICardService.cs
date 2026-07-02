using Backend.DTOs;

namespace Backend.Services;

public interface ICardService
{
    Task<List<CardDto>> GetCardsAsync(Guid columnId, Guid userId);
    Task<CardDto?> CreateCardAsync(Guid columnId, CreateCardRequest request, Guid userId);
    Task<CardDto?> UpdateCardAsync(Guid cardId, UpdateCardRequest request, Guid userId);
    Task<bool> DeleteCardAsync(Guid cardId, Guid userId);
    Task<CardDto?> MoveCardAsync(Guid cardId, MoveCardRequest request, Guid userId);
    Task<LabelDto?> CreateLabelAsync(Guid boardId, CreateLabelRequest request, Guid userId);
    Task<bool> AddLabelToCardAsync(Guid cardId, Guid labelId, Guid userId);
    Task<bool> RemoveLabelFromCardAsync(Guid cardId, Guid labelId, Guid userId);
    Task<bool> AddAssigneeAsync(Guid cardId, Guid assigneeId, Guid userId);
    Task<bool> RemoveAssigneeAsync(Guid cardId, Guid assigneeId, Guid userId);
}
