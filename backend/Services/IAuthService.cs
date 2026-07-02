using System.Security.Claims;
using Backend.DTOs;

namespace Backend.Services;

public interface IAuthService
{
    Task<string> HandleGoogleCallbackAsync(ClaimsPrincipal principal);
    Task<UserDto?> GetCurrentUserAsync(Guid userId);
}
