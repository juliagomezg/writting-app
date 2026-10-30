using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using writing_app.Backend.Infrastructure;
using writing_app.Backend.Models;

namespace writing_app.Backend.Controllers;

[ApiController]
public class ReferencesController : ControllerBase
{
    private readonly AppDb _db;
    public ReferencesController(AppDb db) => _db = db;

    [HttpGet("api/projects/{projectId}/references")]
    public async Task<IActionResult> List(Guid projectId, CancellationToken ct)
    {
        var refs = await _db.References
            .Where(r => r.ProjectId == projectId)
            .OrderByDescending(r => r.UpdatedAt)
            .ToListAsync(ct);
        return Ok(refs);
    }

    [HttpPost("api/projects/{projectId}/references")]
    public async Task<IActionResult> Create(Guid projectId, [FromBody] ReferenceRequest req, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct)) return NotFound();
        if (string.IsNullOrWhiteSpace(req.Title))
            return BadRequest(new { error = "El título es obligatorio." });

        var reference = new WritingReference
        {
            ProjectId = projectId,
            Title = req.Title.Trim(),
            Content = req.Content?.Trim(),
            Url = req.Url?.Trim(),
            Type = req.Type is "url" or "text" ? req.Type : "text"
        };
        _db.References.Add(reference);
        await _db.SaveChangesAsync(ct);
        return Ok(reference);
    }

    [HttpPut("api/references/{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ReferenceRequest req, CancellationToken ct)
    {
        var reference = await _db.References.FindAsync([id], ct);
        if (reference is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(req.Title)) reference.Title = req.Title.Trim();
        reference.Content = req.Content?.Trim();
        reference.Url = req.Url?.Trim();
        if (req.Type is "url" or "text") reference.Type = req.Type;
        reference.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(reference);
    }

    [HttpDelete("api/references/{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var reference = await _db.References.FindAsync([id], ct);
        if (reference is null) return NotFound();
        _db.References.Remove(reference);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

public record ReferenceRequest(string? Title, string? Content, string? Url, string? Type);
