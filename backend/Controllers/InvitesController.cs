using System.Security.Claims;
using Backend.DTOs;
using Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Authorize]
public class InvitesController(IBoardInviteService inviteService) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("api/boards/{boardId:guid}/invites")]
    public async Task<IActionResult> CreateInvite(Guid boardId, [FromBody] CreateInviteRequest request)
    {
        var invite = await inviteService.CreateInviteAsync(boardId, request, UserId);
        return invite is null ? Forbid() : Ok(invite);
    }

    [HttpGet("api/boards/{boardId:guid}/invites")]
    public async Task<IActionResult> GetInvites(Guid boardId) =>
        Ok(await inviteService.GetInvitesAsync(boardId, UserId));

    [HttpDelete("api/boards/{boardId:guid}/invites/{inviteId:guid}")]
    public async Task<IActionResult> RevokeInvite(Guid boardId, Guid inviteId)
    {
        var revoked = await inviteService.RevokeInviteAsync(inviteId, UserId);
        return revoked ? NoContent() : NotFound();
    }

    [HttpPost("api/invites/redeem")]
    public async Task<IActionResult> RedeemInvite([FromBody] RedeemInviteRequest request)
    {
        var board = await inviteService.RedeemInviteAsync(request, UserId);
        return board is null ? BadRequest("Invalid invite code.") : Ok(board);
    }
}
