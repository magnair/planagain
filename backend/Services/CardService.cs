using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Ganss.Xss;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

public class CardService(KanbanDbContext db) : ICardService
{
    private static readonly HtmlSanitizer _sanitizer = BuildSanitizer();

    private static HtmlSanitizer BuildSanitizer()
    {
        var s = new HtmlSanitizer();
        s.AllowedTags.Clear();
        foreach (var tag in new[] { "p", "strong", "em", "s", "u", "ul", "ol", "li",
            "span", "a", "img", "table", "thead", "tbody", "tr", "th", "td",
            "br", "h1", "h2", "h3", "h4", "h5", "h6",
            "blockquote", "code", "pre", "mark" })
            s.AllowedTags.Add(tag);

        s.AllowedAttributes.Clear();
        foreach (var attr in new[] { "href", "src", "alt", "style", "colspan", "rowspan", "target", "rel", "class" })
            s.AllowedAttributes.Add(attr);

        s.AllowedCssProperties.Clear();
        foreach (var css in new[] { "color", "background-color", "font-size", "font-weight", "font-style", "text-decoration" })
            s.AllowedCssProperties.Add(css);

        s.AllowedSchemes.Add("https");
        s.AllowedSchemes.Add("http");

        // Force rel="noopener noreferrer" on links
        s.PostProcessNode += (_, e) =>
        {
            if (e.Node is AngleSharp.Dom.IElement el && el.TagName.Equals("A", StringComparison.OrdinalIgnoreCase))
                el.SetAttribute("rel", "noopener noreferrer");
        };

        return s;
    }

    private static string? SanitizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return null;
        var clean = _sanitizer.Sanitize(description);
        return string.IsNullOrWhiteSpace(clean) ? null : clean;
    }

    public async Task<List<CardDto>> GetCardsAsync(Guid columnId, Guid userId)
    {
        var column = await db.Columns.FindAsync(columnId);
        if (column is null || !await HasAccessAsync(column.BoardId, userId)) return [];

        return await db.Cards
            .Where(c => c.ColumnId == columnId)
            .OrderBy(c => c.Order)
            .Include(c => c.Assignees).ThenInclude(a => a.User)
            .Include(c => c.Labels).ThenInclude(l => l.Label)
            .Include(c => c.ChecklistItems)
            .Include(c => c.Links)
            .Select(c => ToDto(c))
            .ToListAsync();
    }

    public async Task<CardDto?> CreateCardAsync(Guid columnId, CreateCardRequest request, Guid userId)
    {
        var column = await db.Columns.FindAsync(columnId);
        if (column is null || !await IsEditorOrOwnerAsync(column.BoardId, userId)) return null;

        var maxOrder = await db.Cards
            .Where(c => c.ColumnId == columnId)
            .Select(c => (int?)c.Order)
            .MaxAsync() ?? -1;

        var card = new Card
        {
            Id = Guid.NewGuid(),
            ColumnId = columnId,
            SwimlaneId = request.SwimlaneId,
            Title = request.Title,
            Description = SanitizeDescription(request.Description),
            DueDate = request.DueDate,
            Priority = request.Priority,
            Order = maxOrder + 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Cards.Add(card);
        await db.SaveChangesAsync();
        return ToDto(card);
    }

    public async Task<CardDto?> UpdateCardAsync(Guid cardId, UpdateCardRequest request, Guid userId)
    {
        var card = await db.Cards
            .Include(c => c.Assignees).ThenInclude(a => a.User)
            .Include(c => c.Labels).ThenInclude(l => l.Label)
            .Include(c => c.ChecklistItems)
            .Include(c => c.Links)
            .FirstOrDefaultAsync(c => c.Id == cardId);

        if (card is null) return null;
        var column = await db.Columns.FindAsync(card.ColumnId);
        if (column is null || !await IsEditorOrOwnerAsync(column.BoardId, userId)) return null;

        card.Title = request.Title;
        card.Description = SanitizeDescription(request.Description);
        card.Priority = request.Priority;
        card.DueDate = request.DueDate?.ToUniversalTime();
        card.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return ToDto(card);
    }

    public async Task<bool> DeleteCardAsync(Guid cardId, Guid userId)
    {
        var card = await db.Cards.Include(c => c.Column).FirstOrDefaultAsync(c => c.Id == cardId);
        if (card is null || !await IsEditorOrOwnerAsync(card.Column.BoardId, userId)) return false;

        db.Cards.Remove(card);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<CardDto?> MoveCardAsync(Guid cardId, MoveCardRequest request, Guid userId)
    {
        var card = await db.Cards
            .Include(c => c.Assignees).ThenInclude(a => a.User)
            .Include(c => c.Labels).ThenInclude(l => l.Label)
            .Include(c => c.ChecklistItems)
            .Include(c => c.Links)
            .FirstOrDefaultAsync(c => c.Id == cardId);

        if (card is null) return null;
        var sourceColumn = await db.Columns.FindAsync(card.ColumnId);
        if (sourceColumn is null || !await IsEditorOrOwnerAsync(sourceColumn.BoardId, userId)) return null;

        var targetColumn = await db.Columns.FindAsync(request.TargetColumnId);
        if (targetColumn is null || targetColumn.BoardId != sourceColumn.BoardId) return null;

        // Shift cards in target column to make room
        var targetCards = await db.Cards
            .Where(c => c.ColumnId == request.TargetColumnId && c.Id != cardId)
            .OrderBy(c => c.Order)
            .ToListAsync();

        for (var i = 0; i < targetCards.Count; i++)
            targetCards[i].Order = i >= request.TargetOrder ? i + 1 : i;

        card.ColumnId = request.TargetColumnId;
        card.SwimlaneId = request.TargetSwimlaneId;
        card.Order = request.TargetOrder;
        card.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return ToDto(card);
    }

    public async Task<LabelDto?> CreateLabelAsync(Guid boardId, CreateLabelRequest request, Guid userId)
    {
        if (!await IsEditorOrOwnerAsync(boardId, userId)) return null;

        var label = new Label { Id = Guid.NewGuid(), BoardId = boardId, Name = request.Name, Color = request.Color };
        db.Labels.Add(label);
        await db.SaveChangesAsync();
        return new LabelDto(label.Id, label.Name, label.Color);
    }

    public async Task<bool> AddLabelToCardAsync(Guid cardId, Guid labelId, Guid userId)
    {
        var card = await db.Cards.Include(c => c.Column).FirstOrDefaultAsync(c => c.Id == cardId);
        if (card is null || !await IsEditorOrOwnerAsync(card.Column.BoardId, userId)) return false;
        if (await db.CardLabels.AnyAsync(cl => cl.CardId == cardId && cl.LabelId == labelId)) return true;

        db.CardLabels.Add(new CardLabel { CardId = cardId, LabelId = labelId });
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveLabelFromCardAsync(Guid cardId, Guid labelId, Guid userId)
    {
        var card = await db.Cards.Include(c => c.Column).FirstOrDefaultAsync(c => c.Id == cardId);
        if (card is null || !await IsEditorOrOwnerAsync(card.Column.BoardId, userId)) return false;

        var cardLabel = await db.CardLabels.FirstOrDefaultAsync(cl => cl.CardId == cardId && cl.LabelId == labelId);
        if (cardLabel is null) return false;

        db.CardLabels.Remove(cardLabel);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AddAssigneeAsync(Guid cardId, Guid assigneeId, Guid userId)
    {
        var card = await db.Cards.Include(c => c.Column).FirstOrDefaultAsync(c => c.Id == cardId);
        if (card is null || !await IsEditorOrOwnerAsync(card.Column.BoardId, userId)) return false;
        if (await db.CardAssignees.AnyAsync(ca => ca.CardId == cardId && ca.UserId == assigneeId)) return true;

        db.CardAssignees.Add(new CardAssignee { CardId = cardId, UserId = assigneeId });
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveAssigneeAsync(Guid cardId, Guid assigneeId, Guid userId)
    {
        var card = await db.Cards.Include(c => c.Column).FirstOrDefaultAsync(c => c.Id == cardId);
        if (card is null || !await IsEditorOrOwnerAsync(card.Column.BoardId, userId)) return false;

        var assignee = await db.CardAssignees.FirstOrDefaultAsync(ca => ca.CardId == cardId && ca.UserId == assigneeId);
        if (assignee is null) return false;

        db.CardAssignees.Remove(assignee);
        await db.SaveChangesAsync();
        return true;
    }

    private static CardDto ToDto(Card c) => new(
        c.Id, c.ColumnId, c.SwimlaneId, c.Title, c.Description, c.DueDate, c.Priority, c.Order,
        c.Assignees.Select(a => new UserDto(a.User.Id, a.User.Email, a.User.Name, a.User.AvatarUrl)).ToList(),
        c.Labels.Select(l => new LabelDto(l.Label.Id, l.Label.Name, l.Label.Color)).ToList(),
        c.ChecklistItems.Count,
        c.ChecklistItems.Count(ci => ci.IsCompleted),
        c.Links.Count,
        c.CreatedAt, c.UpdatedAt);

    private async Task<bool> HasAccessAsync(Guid boardId, Guid userId) =>
        await db.Boards.AnyAsync(b => b.Id == boardId &&
            (b.OwnerId == userId || b.Members.Any(m => m.UserId == userId)));

    private async Task<bool> IsEditorOrOwnerAsync(Guid boardId, Guid userId) =>
        await db.Boards.AnyAsync(b => b.Id == boardId && (
            b.OwnerId == userId ||
            b.Members.Any(m => m.UserId == userId && (m.Role == BoardRole.Owner || m.Role == BoardRole.Editor))));
}
