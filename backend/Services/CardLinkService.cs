using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

public class CardLinkService(KanbanDbContext db) : ICardLinkService
{
    public async Task<List<CardLinkDto>> GetLinksAsync(Guid cardId, Guid userId)
    {
        var card = await db.Cards.Include(c => c.Column).FirstOrDefaultAsync(c => c.Id == cardId);
        if (card is null || !await HasAccessAsync(card.Column.BoardId, userId)) return [];

        return await db.CardLinks
            .Where(cl => cl.CardId == cardId)
            .Select(cl => new CardLinkDto(cl.Id, cl.Url, cl.Title))
            .ToListAsync();
    }

    public async Task<CardLinkDto?> CreateLinkAsync(Guid cardId, CreateCardLinkRequest request, Guid userId)
    {
        var card = await db.Cards.Include(c => c.Column).FirstOrDefaultAsync(c => c.Id == cardId);
        if (card is null || !await IsEditorOrOwnerAsync(card.Column.BoardId, userId)) return null;

        var link = new CardLink
        {
            Id = Guid.NewGuid(),
            CardId = cardId,
            Url = request.Url,
            Title = request.Title
        };

        db.CardLinks.Add(link);
        await db.SaveChangesAsync();
        return new CardLinkDto(link.Id, link.Url, link.Title);
    }

    public async Task<bool> DeleteLinkAsync(Guid linkId, Guid userId)
    {
        var link = await db.CardLinks
            .Include(cl => cl.Card).ThenInclude(c => c.Column)
            .FirstOrDefaultAsync(cl => cl.Id == linkId);

        if (link is null || !await IsEditorOrOwnerAsync(link.Card.Column.BoardId, userId)) return false;

        db.CardLinks.Remove(link);
        await db.SaveChangesAsync();
        return true;
    }

    private async Task<bool> HasAccessAsync(Guid boardId, Guid userId) =>
        await db.Boards.AnyAsync(b => b.Id == boardId &&
            (b.OwnerId == userId || b.Members.Any(m => m.UserId == userId)));

    private async Task<bool> IsEditorOrOwnerAsync(Guid boardId, Guid userId) =>
        await db.Boards.AnyAsync(b => b.Id == boardId && (
            b.OwnerId == userId ||
            b.Members.Any(m => m.UserId == userId && (m.Role == BoardRole.Owner || m.Role == BoardRole.Editor))));
}
