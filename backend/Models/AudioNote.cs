namespace writing_app.Backend.Models;

public class AudioNote
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public string Title { get; set; } = "";
    public string FilePath { get; set; } = "";
    public string OriginalFileName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
