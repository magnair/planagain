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
public class SwimlanesController(ISwimlaneService swimlaneService, IHubContext<KanbanHub> hub) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("api/boards/{boardId:guid}/swimlanes")]
    public async Task<IActionResult> GetSwimlanes(Guid boardId) =>
        Ok(await swimlaneService.GetSwimlanesAsync(boardId, UserId));

    [HttpPost("api/boards/{boardId:guid}/swimlanes")]
    public async Task<IActionResult> CreateSwimlane(Guid boardId, [FromBody] CreateSwimlaneRequest request)
    {
        var swimlane = await swimlaneService.CreateSwimlaneAsync(boardId, request, UserId);
        if (swimlane is null) return Forbid();
        await hub.Clients.Group($"board-{boardId}").SendAsync("SwimlaneCreated", swimlane);
        return Ok(swimlane);
    }

    [HttpPut("api/boards/{boardId:guid}/swimlanes/reorder")]
    public async Task<IActionResult> ReorderSwimlanes(Guid boardId, [FromBody] ReorderSwimlanesRequest request)
    {
        var success = await swimlaneService.ReorderSwimlanesAsync(boardId, request, UserId);
        if (!success) return BadRequest();
        await hub.Clients.Group($"board-{boardId}").SendAsync("SwimlanesReordered", request.SwimlaneIds);
        return NoContent();
    }

    [HttpPut("api/swimlanes/{id:guid}")]
    public async Task<IActionResult> UpdateSwimlane(Guid id, [FromBody] UpdateSwimlaneRequest request)
    {
        var swimlane = await swimlaneService.UpdateSwimlaneAsync(id, request, UserId);
        if (swimlane is null) return NotFound();
        await hub.Clients.Group($"board-{swimlane.BoardId}").SendAsync("SwimlaneUpdated", swimlane);
        return Ok(swimlane);
    }

    [HttpDelete("api/swimlanes/{id:guid}")]
    public async Task<IActionResult> DeleteSwimlane(Guid id)
    {
        var deleted = await swimlaneService.DeleteSwimlaneAsync(id, UserId);
        return deleted ? NoContent() : NotFound();
    }
}
