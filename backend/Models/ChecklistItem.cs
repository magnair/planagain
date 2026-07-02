namespace Backend.Models;

public class ChecklistItem
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public int Order { get; set; }

    public Card Card { get; set; } = null!;
}
