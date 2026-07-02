using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

public class ChecklistService(KanbanDbContext db) : IChecklistService
{
    public async Task<List<ChecklistItemDto>> GetItemsAsync(Guid cardId, Guid userId)
    {
        var card = await db.Cards.Include(c => c.Column).FirstOrDefaultAsync(c => c.Id == cardId);
        if (card is null || !await HasAccessAsync(card.Column.BoardId, userId)) return [];

        return await db.ChecklistItems
            .Where(ci => ci.CardId == cardId)
            .OrderBy(ci => ci.Order)
            .Select(ci => new ChecklistItemDto(ci.Id, ci.Title, ci.IsCompleted, ci.Order))
            .ToListAsync();
    }

    public async Task<ChecklistItemDto?> CreateItemAsync(Guid cardId, CreateChecklistItemRequest request, Guid userId)
    {
        var card = await db.Cards.Include(c => c.Column).FirstOrDefaultAsync(c => c.Id == cardId);
        if (card is null || !await IsEditorOrOwnerAsync(card.Column.BoardId, userId)) return null;

        var maxOrder = await db.ChecklistItems
            .Where(ci => ci.CardId == cardId)
            .Select(ci => (int?)ci.Order)
            .MaxAsync() ?? -1;

        var item = new ChecklistItem
        {
            Id = Guid.NewGuid(),
            CardId = cardId,
            Title = request.Title,
            IsCompleted = false,
            Order = maxOrder + 1
        };

        db.ChecklistItems.Add(item);
        await db.SaveChangesAsync();
        return new ChecklistItemDto(item.Id, item.Title, item.IsCompleted, item.Order);
    }

    public async Task<ChecklistItemDto?> UpdateItemAsync(Guid itemId, UpdateChecklistItemRequest request, Guid userId)
    {
        var item = await db.ChecklistItems
            .Include(ci => ci.Card).ThenInclude(c => c.Column)
            .FirstOrDefaultAsync(ci => ci.Id == itemId);

        if (item is null || !await IsEditorOrOwnerAsync(item.Card.Column.BoardId, userId)) return null;

        item.Title = request.Title;
        item.IsCompleted = request.IsCompleted;
        await db.SaveChangesAsync();
        return new ChecklistItemDto(item.Id, item.Title, item.IsCompleted, item.Order);
    }

    public async Task<bool> DeleteItemAsync(Guid itemId, Guid userId)
    {
        var item = await db.ChecklistItems
            .Include(ci => ci.Card).ThenInclude(c => c.Column)
            .FirstOrDefaultAsync(ci => ci.Id == itemId);

        if (item is null || !await IsEditorOrOwnerAsync(item.Card.Column.BoardId, userId)) return false;

        db.ChecklistItems.Remove(item);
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
