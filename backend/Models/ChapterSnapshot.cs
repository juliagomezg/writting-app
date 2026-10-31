namespace writing_app.Backend.Models;

public class ChapterSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ChapterId { get; set; }
    public Guid ProjectId { get; set; }
    public string ChapterTitle { get; set; } = "";
    public string Label { get; set; } = "";
    public string Content { get; set; } = "";
    public int WordCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
