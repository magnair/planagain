using System.Security.Claims;
using Backend.DTOs;
using Backend.Hubs;
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Backend.Controllers;

[ApiController]
[Authorize]
public class ChecklistController(IChecklistService checklistService) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("api/cards/{cardId:guid}/checklist")]
    public async Task<IActionResult> GetItems(Guid cardId) =>
        Ok(await checklistService.GetItemsAsync(cardId, UserId));

    [HttpPost("api/cards/{cardId:guid}/checklist")]
    public async Task<IActionResult> CreateItem(Guid cardId, [FromBody] CreateChecklistItemRequest request)
    {
        var item = await checklistService.CreateItemAsync(cardId, request, UserId);
        return item is null ? Forbid() : Ok(item);
    }

    [HttpPut("api/checklist/{id:guid}")]
    public async Task<IActionResult> UpdateItem(Guid id, [FromBody] UpdateChecklistItemRequest request)
    {
        var item = await checklistService.UpdateItemAsync(id, request, UserId);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpDelete("api/checklist/{id:guid}")]
    public async Task<IActionResult> DeleteItem(Guid id)
    {
        var deleted = await checklistService.DeleteItemAsync(id, UserId);
        return deleted ? NoContent() : NotFound();
    }
}
