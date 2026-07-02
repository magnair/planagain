namespace Backend.Models;

public class Board
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid OwnerId { get; set; }
    public DateTime CreatedAt { get; set; }

    public User Owner { get; set; } = null!;
    public ICollection<BoardMember> Members { get; set; } = new List<BoardMember>();
    public ICollection<Column> Columns { get; set; } = new List<Column>();
    public ICollection<Swimlane> Swimlanes { get; set; } = new List<Swimlane>();
    public ICollection<Label> Labels { get; set; } = new List<Label>();
}
