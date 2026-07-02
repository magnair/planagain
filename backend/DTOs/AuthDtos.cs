namespace Backend.DTOs;

public record UserDto(Guid Id, string Email, string Name, string? AvatarUrl);
