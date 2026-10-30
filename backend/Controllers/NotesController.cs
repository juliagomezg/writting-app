using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using writing_app.Backend.Infrastructure;
using writing_app.Backend.Models;

namespace writing_app.Backend.Controllers;

[ApiController]
public class NotesController : ControllerBase
{
    private readonly AppDb _db;
    public NotesController(AppDb db) => _db = db;

    [HttpGet("api/projects/{projectId}/notes")]
    public async Task<IActionResult> List(Guid projectId, CancellationToken ct)
    {
        var notes = await _db.Notes
            .Where(n => n.ProjectId == projectId)
            .OrderByDescending(n => n.UpdatedAt)
            .ToListAsync(ct);
        return Ok(notes);
    }

    [HttpPost("api/projects/{projectId}/notes")]
    public async Task<IActionResult> Create(Guid projectId, [FromBody] NoteRequest req, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct)) return NotFound();

        var note = new Note
        {
            ProjectId = projectId,
            Title = string.IsNullOrWhiteSpace(req.Title) ? "Sin título" : req.Title.Trim(),
            Content = req.Content?.Trim() ?? ""
        };
        _db.Notes.Add(note);
        await _db.SaveChangesAsync(ct);
        return Ok(note);
    }

    [HttpPut("api/notes/{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] NoteRequest req, CancellationToken ct)
    {
        var note = await _db.Notes.FindAsync([id], ct);
        if (note is null) return NotFound();

        note.Title = string.IsNullOrWhiteSpace(req.Title) ? note.Title : req.Title.Trim();
        note.Content = req.Content?.Trim() ?? note.Content;
        note.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(note);
    }

    [HttpDelete("api/notes/{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var note = await _db.Notes.FindAsync([id], ct);
        if (note is null) return NotFound();
        _db.Notes.Remove(note);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

public record NoteRequest(string? Title, string? Content);
