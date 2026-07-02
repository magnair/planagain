using Backend.Data;
using Backend.DTOs;
using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Services;

public class SwimlaneService(KanbanDbContext db) : ISwimlaneService
{
    public async Task<List<SwimlaneDto>> GetSwimlanesAsync(Guid boardId, Guid userId)
    {
        if (!await HasAccessAsync(boardId, userId)) return [];

        return await db.Swimlanes
            .Where(s => s.BoardId == boardId)
            .OrderBy(s => s.Order)
            .Select(s => new SwimlaneDto(s.Id, s.BoardId, s.Name, s.Order))
            .ToListAsync();
    }

    public async Task<SwimlaneDto?> CreateSwimlaneAsync(Guid boardId, CreateSwimlaneRequest request, Guid userId)
    {
        if (!await IsEditorOrOwnerAsync(boardId, userId)) return null;

        var maxOrder = await db.Swimlanes
            .Where(s => s.BoardId == boardId)
            .Select(s => (int?)s.Order)
            .MaxAsync() ?? -1;

        var swimlane = new Swimlane
        {
            Id = Guid.NewGuid(),
            BoardId = boardId,
            Name = request.Name,
            Order = maxOrder + 1
        };

        db.Swimlanes.Add(swimlane);
        await db.SaveChangesAsync();
        return new SwimlaneDto(swimlane.Id, swimlane.BoardId, swimlane.Name, swimlane.Order);
    }

    public async Task<SwimlaneDto?> UpdateSwimlaneAsync(Guid swimlaneId, UpdateSwimlaneRequest request, Guid userId)
    {
        var swimlane = await db.Swimlanes.FindAsync(swimlaneId);
        if (swimlane is null || !await IsEditorOrOwnerAsync(swimlane.BoardId, userId)) return null;

        swimlane.Name = request.Name;
        await db.SaveChangesAsync();
        return new SwimlaneDto(swimlane.Id, swimlane.BoardId, swimlane.Name, swimlane.Order);
    }

    public async Task<bool> DeleteSwimlaneAsync(Guid swimlaneId, Guid userId)
    {
        var swimlane = await db.Swimlanes.FindAsync(swimlaneId);
        if (swimlane is null || !await IsEditorOrOwnerAsync(swimlane.BoardId, userId)) return false;

        db.Swimlanes.Remove(swimlane);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ReorderSwimlanesAsync(Guid boardId, ReorderSwimlanesRequest request, Guid userId)
    {
        if (!await IsEditorOrOwnerAsync(boardId, userId)) return false;

        var swimlanes = await db.Swimlanes.Where(s => s.BoardId == boardId).ToListAsync();
        if (swimlanes.Count != request.SwimlaneIds.Count) return false;

        for (var i = 0; i < request.SwimlaneIds.Count; i++)
        {
            var s = swimlanes.FirstOrDefault(x => x.Id == request.SwimlaneIds[i]);
            if (s is null) return false;
            s.Order = i;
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
