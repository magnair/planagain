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
public class ColumnsController(IColumnService columnService, IHubContext<KanbanHub> hub) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("api/boards/{boardId:guid}/columns")]
    public async Task<IActionResult> GetColumns(Guid boardId) =>
        Ok(await columnService.GetColumnsAsync(boardId, UserId));

    [HttpPost("api/boards/{boardId:guid}/columns")]
    public async Task<IActionResult> CreateColumn(Guid boardId, [FromBody] CreateColumnRequest request)
    {
        var column = await columnService.CreateColumnAsync(boardId, request, UserId);
        if (column is null) return Forbid();
        await hub.Clients.Group($"board-{boardId}").SendAsync("ColumnCreated", column);
        return Ok(column);
    }

    [HttpPut("api/boards/{boardId:guid}/columns/reorder")]
    public async Task<IActionResult> ReorderColumns(Guid boardId, [FromBody] ReorderColumnsRequest request)
    {
        var success = await columnService.ReorderColumnsAsync(boardId, request, UserId);
        if (!success) return BadRequest();
        await hub.Clients.Group($"board-{boardId}").SendAsync("ColumnsReordered", request.ColumnIds);
        return NoContent();
    }

    [HttpPut("api/columns/{id:guid}")]
    public async Task<IActionResult> UpdateColumn(Guid id, [FromBody] UpdateColumnRequest request)
    {
        var column = await columnService.UpdateColumnAsync(id, request, UserId);
        if (column is null) return NotFound();
        await hub.Clients.Group($"board-{column.BoardId}").SendAsync("ColumnUpdated", column);
        return Ok(column);
    }

    [HttpDelete("api/columns/{id:guid}")]
    public async Task<IActionResult> DeleteColumn(Guid id)
    {
        var deleted = await columnService.DeleteColumnAsync(id, UserId);
        return deleted ? NoContent() : NotFound();
    }
}
