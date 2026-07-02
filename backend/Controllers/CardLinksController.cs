using System.Security.Claims;
using Backend.DTOs;
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Authorize]
public class CardLinksController(ICardLinkService cardLinkService) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("api/cards/{cardId:guid}/links")]
    public async Task<IActionResult> GetLinks(Guid cardId) =>
        Ok(await cardLinkService.GetLinksAsync(cardId, UserId));

    [HttpPost("api/cards/{cardId:guid}/links")]
    public async Task<IActionResult> CreateLink(Guid cardId, [FromBody] CreateCardLinkRequest request)
    {
        var link = await cardLinkService.CreateLinkAsync(cardId, request, UserId);
        return link is null ? Forbid() : Ok(link);
    }

    [HttpDelete("api/links/{id:guid}")]
    public async Task<IActionResult> DeleteLink(Guid id)
    {
        var deleted = await cardLinkService.DeleteLinkAsync(id, UserId);
        return deleted ? NoContent() : NotFound();
    }
}
