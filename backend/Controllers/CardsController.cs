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
public class CardsController(ICardService cardService, IHubContext<KanbanHub> hub) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("api/columns/{columnId:guid}/cards")]
    public async Task<IActionResult> GetCards(Guid columnId) =>
        Ok(await cardService.GetCardsAsync(columnId, UserId));

    [HttpPost("api/columns/{columnId:guid}/cards")]
    public async Task<IActionResult> CreateCard(Guid columnId, [FromBody] CreateCardRequest request)
    {
        var card = await cardService.CreateCardAsync(columnId, request, UserId);
        if (card is null) return Forbid();
        await hub.Clients.Group($"board-{await GetBoardIdForColumn(columnId)}").SendAsync("CardCreated", card);
        return Ok(card);
    }

    [HttpPut("api/cards/{id:guid}")]
    public async Task<IActionResult> UpdateCard(Guid id, [FromBody] UpdateCardRequest request)
    {
        var card = await cardService.UpdateCardAsync(id, request, UserId);
        if (card is null) return NotFound();
        await hub.Clients.Group($"board-{await GetBoardIdForColumn(card.ColumnId)}").SendAsync("CardUpdated", card);
        return Ok(card);
    }

    [HttpDelete("api/cards/{id:guid}")]
    public async Task<IActionResult> DeleteCard(Guid id)
    {
        var deleted = await cardService.DeleteCardAsync(id, UserId);
        return deleted ? NoContent() : NotFound();
    }

    [HttpPost("api/cards/{id:guid}/move")]
    public async Task<IActionResult> MoveCard(Guid id, [FromBody] MoveCardRequest request)
    {
        var card = await cardService.MoveCardAsync(id, request, UserId);
        if (card is null) return NotFound();
        await hub.Clients.Group($"board-{await GetBoardIdForColumn(card.ColumnId)}").SendAsync("CardMoved", card);
        return Ok(card);
    }

    [HttpPost("api/boards/{boardId:guid}/labels")]
    public async Task<IActionResult> CreateLabel(Guid boardId, [FromBody] CreateLabelRequest request)
    {
        var label = await cardService.CreateLabelAsync(boardId, request, UserId);
        return label is null ? Forbid() : Ok(label);
    }

    [HttpPost("api/cards/{id:guid}/labels/{labelId:guid}")]
    public async Task<IActionResult> AddLabel(Guid id, Guid labelId)
    {
        var success = await cardService.AddLabelToCardAsync(id, labelId, UserId);
        return success ? NoContent() : NotFound();
    }

    [HttpDelete("api/cards/{id:guid}/labels/{labelId:guid}")]
    public async Task<IActionResult> RemoveLabel(Guid id, Guid labelId)
    {
        var success = await cardService.RemoveLabelFromCardAsync(id, labelId, UserId);
        return success ? NoContent() : NotFound();
    }

    [HttpPost("api/cards/{id:guid}/assignees/{assigneeId:guid}")]
    public async Task<IActionResult> AddAssignee(Guid id, Guid assigneeId)
    {
        var success = await cardService.AddAssigneeAsync(id, assigneeId, UserId);
        return success ? NoContent() : NotFound();
    }

    [HttpDelete("api/cards/{id:guid}/assignees/{assigneeId:guid}")]
    public async Task<IActionResult> RemoveAssignee(Guid id, Guid assigneeId)
    {
        var success = await cardService.RemoveAssigneeAsync(id, assigneeId, UserId);
        return success ? NoContent() : NotFound();
    }

    // Needed to resolve board group for SignalR broadcast; uses the db via DI indirectly through the service
    private async Task<Guid> GetBoardIdForColumn(Guid columnId)
    {
        // Resolved via a lightweight query — extracted to avoid duplicating db dependency in controller
        using var scope = HttpContext.RequestServices.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Backend.Data.KanbanDbContext>();
        var col = await db.Columns.FindAsync(columnId);
        return col?.BoardId ?? Guid.Empty;
    }
}
