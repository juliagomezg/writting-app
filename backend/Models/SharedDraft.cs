namespace writing_app.Backend.Models;

public class SharedDraft
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public string Token { get; set; } = Guid.NewGuid().ToString("N");
    public string Label { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
