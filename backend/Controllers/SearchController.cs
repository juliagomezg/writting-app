using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using writing_app.Backend.Infrastructure;

namespace writing_app.Backend.Controllers;

[ApiController]
public class SearchController : ControllerBase
{
    private readonly AppDb _db;
    public SearchController(AppDb db) => _db = db;

    [HttpGet("api/projects/{projectId}/search")]
    public async Task<IActionResult> Search(Guid projectId, [FromQuery] string q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
            return Ok(new { chapters = Array.Empty<object>(), notes = Array.Empty<object>(), characters = Array.Empty<object>(), references = Array.Empty<object>() });

        var query = q.Trim();

        var chapters = await _db.Chapters
            .Where(c => c.ProjectId == projectId && (c.Title.Contains(query) || c.Content.Contains(query) || (c.Synopsis != null && c.Synopsis.Contains(query))))
            .Select(c => new { c.Id, c.Title, c.WordCount, Excerpt = Excerpt(c.Content, query) })
            .ToListAsync(ct);

        var notes = await _db.Notes
            .Where(n => n.ProjectId == projectId && (n.Title.Contains(query) || n.Content.Contains(query)))
            .Select(n => new { n.Id, n.Title, Excerpt = Excerpt(n.Content, query) })
            .ToListAsync(ct);

        var characters = await _db.Characters
            .Where(c => c.ProjectId == projectId && (c.Name.Contains(query) || (c.Description != null && c.Description.Contains(query)) || (c.Personality != null && c.Personality.Contains(query)) || (c.Backstory != null && c.Backstory.Contains(query))))
            .Select(c => new { c.Id, Name = c.Name, Excerpt = Excerpt(c.Description ?? c.Backstory ?? "", query) })
            .ToListAsync(ct);

        var references = await _db.References
            .Where(r => r.ProjectId == projectId && (r.Title.Contains(query) || (r.Content != null && r.Content.Contains(query)) || (r.Url != null && r.Url.Contains(query))))
            .Select(r => new { r.Id, r.Title, r.Type, Excerpt = Excerpt(r.Content ?? r.Url ?? "", query) })
            .ToListAsync(ct);

        return Ok(new { chapters, notes, characters, references });
    }

    private static string Excerpt(string text, string query, int maxLen = 160)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var idx = text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return text.Length > maxLen ? text[..maxLen] + "…" : text;
        var start = Math.Max(0, idx - 50);
        var end = Math.Min(text.Length, start + maxLen);
        return (start > 0 ? "…" : "") + text[start..end] + (end < text.Length ? "…" : "");
    }
}
