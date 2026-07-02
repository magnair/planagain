namespace Backend.Models;

public enum CardPriority { Low, Medium, High, Critical }

public class Card
{
    public Guid Id { get; set; }
    public Guid ColumnId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? DueDate { get; set; }
    public CardPriority Priority { get; set; }
    public int Order { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Guid? SwimlaneId { get; set; }

    public Column Column { get; set; } = null!;
    public Swimlane? Swimlane { get; set; }
    public ICollection<CardAssignee> Assignees { get; set; } = new List<CardAssignee>();
    public ICollection<CardLabel> Labels { get; set; } = new List<CardLabel>();
    public ICollection<ChecklistItem> ChecklistItems { get; set; } = new List<ChecklistItem>();
    public ICollection<CardLink> Links { get; set; } = new List<CardLink>();
}
