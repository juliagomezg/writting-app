using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using writing_app.Backend.Infrastructure;
using writing_app.Backend.Models;

namespace writing_app.Backend.Controllers;

[ApiController]
public class SnapshotsController : ControllerBase
{
    private readonly AppDb _db;
    public SnapshotsController(AppDb db) => _db = db;

    [HttpGet("api/projects/{projectId}/snapshots")]
    public async Task<IActionResult> List(Guid projectId, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct)) return NotFound();

        var snapshots = await _db.Snapshots
            .Where(s => s.ProjectId == projectId)
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => new { s.Id, s.ChapterId, s.ChapterTitle, s.Label, s.WordCount, s.CreatedAt })
            .ToListAsync(ct);

        return Ok(snapshots);
    }

    [HttpGet("api/snapshots/{id}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var s = await _db.Snapshots.FindAsync([id], ct);
        if (s is null) return NotFound();
        return Ok(s);
    }

    [HttpPost("api/chapters/{chapterId}/snapshots")]
    public async Task<IActionResult> Create(Guid chapterId, [FromBody] CreateSnapshotRequest req, CancellationToken ct)
    {
        var chapter = await _db.Chapters.FindAsync([chapterId], ct);
        if (chapter is null) return NotFound();

        var snapshot = new ChapterSnapshot
        {
            ChapterId = chapterId,
            ProjectId = chapter.ProjectId,
            ChapterTitle = chapter.Title,
            Label = req.Label?.Trim() ?? "",
            Content = chapter.Content ?? "",
            WordCount = chapter.WordCount,
        };
        _db.Snapshots.Add(snapshot);
        await _db.SaveChangesAsync(ct);

        return Ok(new { snapshot.Id, snapshot.ChapterId, snapshot.ChapterTitle, snapshot.Label, snapshot.WordCount, snapshot.CreatedAt });
    }

    [HttpDelete("api/snapshots/{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var s = await _db.Snapshots.FindAsync([id], ct);
        if (s is null) return NotFound();
        _db.Snapshots.Remove(s);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

public record CreateSnapshotRequest(string? Label);
