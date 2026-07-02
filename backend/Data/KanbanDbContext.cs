using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Backend.Data;

public class KanbanDbContext(DbContextOptions<KanbanDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<BoardInvite> BoardInvites => Set<BoardInvite>();
    public DbSet<Column> Columns => Set<Column>();
    public DbSet<Swimlane> Swimlanes => Set<Swimlane>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<CardAssignee> CardAssignees => Set<CardAssignee>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<CardLabel> CardLabels => Set<CardLabel>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<CardLink> CardLinks => Set<CardLink>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>(e =>
        {
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.Email).IsUnique();
            e.HasIndex(u => u.GoogleId).IsUnique();
            e.Property(u => u.CreatedAt).HasDefaultValueSql("NOW()");
        });

        model.Entity<Board>(e =>
        {
            e.HasKey(b => b.Id);
            e.Property(b => b.CreatedAt).HasDefaultValueSql("NOW()");
            e.HasOne(b => b.Owner).WithMany(u => u.OwnedBoards)
                .HasForeignKey(b => b.OwnerId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<BoardMember>(e =>
        {
            e.HasKey(bm => new { bm.BoardId, bm.UserId });
            e.Property(bm => bm.Role).HasConversion<string>();
            e.HasOne(bm => bm.Board).WithMany(b => b.Members)
                .HasForeignKey(bm => bm.BoardId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(bm => bm.User).WithMany(u => u.BoardMemberships)
                .HasForeignKey(bm => bm.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<BoardInvite>(e =>
        {
            e.HasKey(i => i.Id);
            e.HasIndex(i => i.Code).IsUnique();
            e.Property(i => i.Role).HasConversion<string>();
            e.Property(i => i.CreatedAt).HasDefaultValueSql("NOW()");
            e.HasOne(i => i.Board).WithMany()
                .HasForeignKey(i => i.BoardId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(i => i.CreatedBy).WithMany()
                .HasForeignKey(i => i.CreatedById).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Column>(e =>
        {
            e.HasKey(c => c.Id);
            e.HasOne(c => c.Board).WithMany(b => b.Columns)
                .HasForeignKey(c => c.BoardId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Card>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Priority).HasConversion<string>();
            e.Property(c => c.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(c => c.UpdatedAt).HasDefaultValueSql("NOW()");
            e.HasOne(c => c.Column).WithMany(col => col.Cards)
                .HasForeignKey(c => c.ColumnId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Swimlane).WithMany(s => s.Cards)
                .HasForeignKey(c => c.SwimlaneId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        });

        model.Entity<CardAssignee>(e =>
        {
            e.HasKey(ca => new { ca.CardId, ca.UserId });
            e.HasOne(ca => ca.Card).WithMany(c => c.Assignees)
                .HasForeignKey(ca => ca.CardId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(ca => ca.User).WithMany(u => u.CardAssignments)
                .HasForeignKey(ca => ca.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Label>(e =>
        {
            e.HasKey(l => l.Id);
            e.HasOne(l => l.Board).WithMany(b => b.Labels)
                .HasForeignKey(l => l.BoardId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<CardLabel>(e =>
        {
            e.HasKey(cl => new { cl.CardId, cl.LabelId });
            e.HasOne(cl => cl.Card).WithMany(c => c.Labels)
                .HasForeignKey(cl => cl.CardId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(cl => cl.Label).WithMany(l => l.Cards)
                .HasForeignKey(cl => cl.LabelId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Swimlane>(e =>
        {
            e.HasKey(s => s.Id);
            e.HasOne(s => s.Board).WithMany(b => b.Swimlanes)
                .HasForeignKey(s => s.BoardId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<ChecklistItem>(e =>
        {
            e.HasKey(ci => ci.Id);
            e.HasOne(ci => ci.Card).WithMany(c => c.ChecklistItems)
                .HasForeignKey(ci => ci.CardId).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<CardLink>(e =>
        {
            e.HasKey(cl => cl.Id);
            e.HasOne(cl => cl.Card).WithMany(c => c.Links)
                .HasForeignKey(cl => cl.CardId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
