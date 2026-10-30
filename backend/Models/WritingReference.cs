namespace writing_app.Backend.Models;

public class WritingReference
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public string Title { get; set; } = "";
    public string? Content { get; set; }
    public string? Url { get; set; }
    public string Type { get; set; } = "text"; // text | url
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
