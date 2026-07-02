using Backend.Data;
using Microsoft.EntityFrameworkCore;

namespace Backend.UnitTests.Helpers;

public static class DbContextFactory
{
    public static KanbanDbContext Create()
    {
        var options = new DbContextOptionsBuilder<KanbanDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new KanbanDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
