namespace Backend.Models;

public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string GoogleId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public ICollection<Board> OwnedBoards { get; set; } = new List<Board>();
    public ICollection<BoardMember> BoardMemberships { get; set; } = new List<BoardMember>();
    public ICollection<CardAssignee> CardAssignments { get; set; } = new List<CardAssignee>();
}
