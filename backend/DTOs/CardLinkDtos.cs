using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs;

public record CardLinkDto(Guid Id, string Url, string? Title);

public record CreateCardLinkRequest(
    [Required, MaxLength(2000), Url] string Url,
    [MaxLength(200)] string? Title);
