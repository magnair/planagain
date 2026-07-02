namespace Backend.Models;

public class BoardInvite
{
    public Guid Id { get; set; }
    public string Code { get; set; } = null!;
    public Guid BoardId { get; set; }
    public BoardRole Role { get; set; }
    public Guid CreatedById { get; set; }
    public DateTime CreatedAt { get; set; }

    public Board Board { get; set; } = null!;
    public User CreatedBy { get; set; } = null!;
}
