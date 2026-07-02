using Backend.DTOs;

namespace Backend.Services;

public interface ICardLinkService
{
    Task<List<CardLinkDto>> GetLinksAsync(Guid cardId, Guid userId);
    Task<CardLinkDto?> CreateLinkAsync(Guid cardId, CreateCardLinkRequest request, Guid userId);
    Task<bool> DeleteLinkAsync(Guid linkId, Guid userId);
}
