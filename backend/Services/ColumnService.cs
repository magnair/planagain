using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

public class ColumnService(KanbanDbContext db) : IColumnService
{
    public async Task<List<ColumnDto>> GetColumnsAsync(Guid boardId, Guid userId)
    {
        if (!await HasAccessAsync(boardId, userId)) return [];

        return await db.Columns
            .Where(c => c.BoardId == boardId)
            .OrderBy(c => c.Order)
            .Select(c => new ColumnDto(c.Id, c.BoardId, c.Name, c.Order))
            .ToListAsync();
    }

    public async Task<ColumnDto?> CreateColumnAsync(Guid boardId, CreateColumnRequest request, Guid userId)
    {
        if (!await IsEditorOrOwnerAsync(boardId, userId)) return null;

        var maxOrder = await db.Columns
            .Where(c => c.BoardId == boardId)
            .Select(c => (int?)c.Order)
            .MaxAsync() ?? -1;

        var column = new Column
        {
            Id = Guid.NewGuid(),
            BoardId = boardId,
            Name = request.Name,
            Order = maxOrder + 1
        };

        db.Columns.Add(column);
        await db.SaveChangesAsync();
        return new ColumnDto(column.Id, column.BoardId, column.Name, column.Order);
    }

    public async Task<ColumnDto?> UpdateColumnAsync(Guid columnId, UpdateColumnRequest request, Guid userId)
    {
        var column = await db.Columns.FindAsync(columnId);
        if (column is null || !await IsEditorOrOwnerAsync(column.BoardId, userId)) return null;

        column.Name = request.Name;
        await db.SaveChangesAsync();
        return new ColumnDto(column.Id, column.BoardId, column.Name, column.Order);
    }

    public async Task<bool> DeleteColumnAsync(Guid columnId, Guid userId)
    {
        var column = await db.Columns.FindAsync(columnId);
        if (column is null || !await IsEditorOrOwnerAsync(column.BoardId, userId)) return false;

        db.Columns.Remove(column);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ReorderColumnsAsync(Guid boardId, ReorderColumnsRequest request, Guid userId)
    {
        if (!await IsEditorOrOwnerAsync(boardId, userId)) return false;

        var columns = await db.Columns.Where(c => c.BoardId == boardId).ToListAsync();
        if (columns.Count != request.ColumnIds.Count) return false;

        for (var i = 0; i < request.ColumnIds.Count; i++)
        {
            var col = columns.FirstOrDefault(c => c.Id == request.ColumnIds[i]);
            if (col is null) return false;
            col.Order = i;
        }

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
