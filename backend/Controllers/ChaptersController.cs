using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using writing_app.Backend.Infrastructure;
using writing_app.Backend.Models;

namespace writing_app.Backend.Controllers;

[ApiController]
public class ChaptersController : ControllerBase
{
    private readonly AppDb _db;
    public ChaptersController(AppDb db) => _db = db;

    [HttpGet("api/projects/{projectId}/chapters")]
    public async Task<IActionResult> List(Guid projectId, CancellationToken ct)
    {
        var chapters = await _db.Chapters
            .Where(c => c.ProjectId == projectId)
            .OrderBy(c => c.Order)
            .Select(c => new
            {
                c.Id, c.ProjectId, c.Title, c.Order, c.WordCount, c.Synopsis, c.CreatedAt, c.UpdatedAt
            })
            .ToListAsync(ct);
        return Ok(chapters);
    }

    [HttpGet("api/chapters/{id}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var chapter = await _db.Chapters.FindAsync([id], ct);
        if (chapter is null) return NotFound();
        return Ok(chapter);
    }

    [HttpPost("api/projects/{projectId}/chapters")]
    public async Task<IActionResult> Create(Guid projectId, [FromBody] ChapterRequest req, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct)) return NotFound();

        var maxOrder = await _db.Chapters
            .Where(c => c.ProjectId == projectId)
            .Select(c => (int?)c.Order)
            .MaxAsync(ct) ?? 0;

        var chapter = new Chapter
        {
            ProjectId = projectId,
            Title = string.IsNullOrWhiteSpace(req.Title) ? "Nuevo capítulo" : req.Title.Trim(),
            Content = req.Content?.Trim() ?? "",
            Synopsis = req.Synopsis?.Trim(),
            Order = maxOrder + 1,
            WordCount = CountWords(req.Content ?? "")
        };
        _db.Chapters.Add(chapter);

        var project = await _db.Projects.FindAsync([projectId], ct);
        if (project is not null) project.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(chapter);
    }

    [HttpPut("api/chapters/{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ChapterRequest req, CancellationToken ct)
    {
        var chapter = await _db.Chapters.FindAsync([id], ct);
        if (chapter is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(req.Title)) chapter.Title = req.Title.Trim();
        if (req.Content is not null)
        {
            chapter.Content = req.Content.Trim();
            chapter.WordCount = CountWords(req.Content);
        }
        if (req.Synopsis is not null) chapter.Synopsis = req.Synopsis.Trim();
        chapter.UpdatedAt = DateTime.UtcNow;

        var project = await _db.Projects.FindAsync([chapter.ProjectId], ct);
        if (project is not null) project.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(chapter);
    }

    [HttpDelete("api/chapters/{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var chapter = await _db.Chapters.FindAsync([id], ct);
        if (chapter is null) return NotFound();
        _db.Chapters.Remove(chapter);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("api/projects/{projectId}/chapters/reorder")]
    public async Task<IActionResult> Reorder(Guid projectId, [FromBody] ReorderRequest req, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct)) return NotFound();

        var chapters = await _db.Chapters
            .Where(c => c.ProjectId == projectId)
            .ToListAsync(ct);

        for (var i = 0; i < req.Ids.Count; i++)
        {
            var chapter = chapters.FirstOrDefault(c => c.Id == req.Ids[i]);
            if (chapter is not null) chapter.Order = i + 1;
        }

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static int CountWords(string text) =>
        string.IsNullOrWhiteSpace(text) ? 0
            : text.Split([' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries).Length;
}

public record ChapterRequest(string? Title, string? Content, string? Synopsis);
public record ReorderRequest(List<Guid> Ids);
