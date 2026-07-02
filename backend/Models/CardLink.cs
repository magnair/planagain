namespace Backend.Models;

public class CardLink
{
    public Guid Id { get; set; }
    public Guid CardId { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? Title { get; set; }

    public Card Card { get; set; } = null!;
}
