namespace TreeApi.Entities;

public class Journal
{
    public long Id { get; set; }
    public long EventId { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Text { get; set; } = null!;
    public string? Method { get; set; }
    public string? Path { get; set; }
}