namespace writing_app.Backend.Models;

public class DraftComment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SharedDraftId { get; set; }
    public string ReviewerName { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
