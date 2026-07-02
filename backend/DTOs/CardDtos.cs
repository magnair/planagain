using System.ComponentModel.DataAnnotations;
using Backend.Models;

namespace Backend.DTOs;

public record LabelDto(Guid Id, string Name, string Color);

public record CardDto(
    Guid Id,
    Guid ColumnId,
    Guid? SwimlaneId,
    string Title,
    string? Description,
    DateTime? DueDate,
    CardPriority Priority,
    int Order,
    List<UserDto> Assignees,
    List<LabelDto> Labels,
    int ChecklistTotal,
    int ChecklistCompleted,
    int LinksCount,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record CreateCardRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(20000)] string? Description,
    DateTime? DueDate,
    CardPriority Priority = CardPriority.Medium,
    Guid? SwimlaneId = null);

public record UpdateCardRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(20000)] string? Description,
    DateTime? DueDate,
    CardPriority Priority);

public record MoveCardRequest([Required] Guid TargetColumnId, [Range(0, int.MaxValue)] int TargetOrder, Guid? TargetSwimlaneId = null);

public record CreateLabelRequest(
    [Required, MaxLength(50)] string Name,
    [Required, RegularExpression("^#[0-9A-Fa-f]{6}$")] string Color);
