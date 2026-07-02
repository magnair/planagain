namespace Backend.Models;

public class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;

    public Board Board { get; set; } = null!;
    public ICollection<CardLabel> Cards { get; set; } = new List<CardLabel>();
}
