using System.ComponentModel.DataAnnotations;
using Backend.Models;

namespace Backend.DTOs;

public record BoardDto(
    Guid Id,
    string Name,
    string? Description,
    UserDto Owner,
    BoardRole UserRole,
    DateTime CreatedAt,
    int MemberCount);

public record BoardMemberDto(Guid UserId, string Name, string Email, string? AvatarUrl, BoardRole Role);

public record CreateBoardRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(500)] string? Description);

public record UpdateBoardRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(500)] string? Description);

public record AddMemberRequest(
    [Required, EmailAddress] string Email,
    BoardRole Role);

public record UpdateMemberRoleRequest(BoardRole Role);

public record BoardInviteDto(Guid Id, string Code, BoardRole Role, DateTime CreatedAt);

public record CreateInviteRequest(BoardRole Role);

public record RedeemInviteRequest([Required] string Code);
