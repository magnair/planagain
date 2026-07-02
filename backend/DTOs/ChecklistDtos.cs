using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs;

public record ChecklistItemDto(Guid Id, string Title, bool IsCompleted, int Order);

public record CreateChecklistItemRequest([Required, MaxLength(500)] string Title);

public record UpdateChecklistItemRequest([Required, MaxLength(500)] string Title, bool IsCompleted);
