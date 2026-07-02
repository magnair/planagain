using System.Security.Claims;
using Backend.DTOs;
using Backend.Hubs;
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Backend.Controllers;

[ApiController]
[Route("api/boards")]
[Authorize]
public class BoardsController(IBoardService boardService, IHubContext<KanbanHub> hub) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetBoards() =>
        Ok(await boardService.GetBoardsForUserAsync(UserId));

    [HttpPost]
    public async Task<IActionResult> CreateBoard([FromBody] CreateBoardRequest request)
    {
        var board = await boardService.CreateBoardAsync(request, UserId);
        return CreatedAtAction(nameof(GetBoard), new { id = board.Id }, board);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetBoard(Guid id)
    {
        var board = await boardService.GetBoardByIdAsync(id, UserId);
        return board is null ? NotFound() : Ok(board);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateBoard(Guid id, [FromBody] UpdateBoardRequest request)
    {
        var board = await boardService.UpdateBoardAsync(id, request, UserId);
        return board is null ? NotFound() : Ok(board);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteBoard(Guid id)
    {
        var deleted = await boardService.DeleteBoardAsync(id, UserId);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("{id:guid}/members")]
    public async Task<IActionResult> GetMembers(Guid id) =>
        Ok(await boardService.GetMembersAsync(id, UserId));

    [HttpPost("{id:guid}/members")]
    public async Task<IActionResult> AddMember(Guid id, [FromBody] AddMemberRequest request)
    {
        var member = await boardService.AddMemberAsync(id, request, UserId);
        if (member is null) return BadRequest("User not found or already a member.");
        await hub.Clients.Group($"board-{id}").SendAsync("MemberAdded", member);
        return Ok(member);
    }

    [HttpPut("{id:guid}/members/{memberId:guid}")]
    public async Task<IActionResult> UpdateMemberRole(Guid id, Guid memberId, [FromBody] UpdateMemberRoleRequest request)
    {
        var updated = await boardService.UpdateMemberRoleAsync(id, memberId, request, UserId);
        return updated ? NoContent() : NotFound();
    }

    [HttpDelete("{id:guid}/members/{memberId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid memberId)
    {
        var removed = await boardService.RemoveMemberAsync(id, memberId, UserId);
        return removed ? NoContent() : NotFound();
    }
}
