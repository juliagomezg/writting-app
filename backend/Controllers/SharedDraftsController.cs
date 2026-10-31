using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using writing_app.Backend.Infrastructure;
using writing_app.Backend.Models;

namespace writing_app.Backend.Controllers;

[ApiController]
public class SharedDraftsController : ControllerBase
{
    private readonly AppDb _db;
    public SharedDraftsController(AppDb db) => _db = db;

    [HttpGet("api/projects/{projectId}/shares")]
    public async Task<IActionResult> List(Guid projectId, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct)) return NotFound();

        var shares = await _db.SharedDrafts
            .Where(s => s.ProjectId == projectId && s.IsActive)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(ct);

        var result = new List<object>();
        foreach (var s in shares)
        {
            var count = await _db.DraftComments.CountAsync(c => c.SharedDraftId == s.Id, ct);
            result.Add(new
            {
                s.Id,
                s.ProjectId,
                s.Token,
                s.Label,
                s.CreatedAt,
                commentCount = count,
            });
        }
        return Ok(result);
    }

    [HttpPost("api/projects/{projectId}/shares")]
    public async Task<IActionResult> Create(Guid projectId, [FromBody] CreateShareRequest req, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct)) return NotFound();

        var share = new SharedDraft
        {
            ProjectId = projectId,
            Label = req.Label?.Trim() ?? "",
        };
        _db.SharedDrafts.Add(share);
        await _db.SaveChangesAsync(ct);
        return Ok(new { share.Id, share.ProjectId, share.Token, share.Label, share.CreatedAt, commentCount = 0 });
    }

    [HttpDelete("api/shares/{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var share = await _db.SharedDrafts.FindAsync([id], ct);
        if (share is null) return NotFound();

        _db.DraftComments.RemoveRange(await _db.DraftComments.Where(c => c.SharedDraftId == id).ToListAsync(ct));
        _db.SharedDrafts.Remove(share);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("api/projects/{projectId}/comments")]
    public async Task<IActionResult> AllProjectComments(Guid projectId, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct)) return NotFound();

        var comments = await _db.DraftComments
            .Join(_db.SharedDrafts.Where(s => s.ProjectId == projectId),
                c => c.SharedDraftId,
                s => s.Id,
                (c, s) => new { c.Id, c.ReviewerName, c.Content, c.CreatedAt, ShareLabel = s.Label })
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(ct);

        return Ok(comments);
    }

    [HttpGet("api/shares/{id}/comments")]
    public async Task<IActionResult> GetComments(Guid id, CancellationToken ct)
    {
        if (!await _db.SharedDrafts.AnyAsync(s => s.Id == id, ct)) return NotFound();

        var comments = await _db.DraftComments
            .Where(c => c.SharedDraftId == id)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(ct);
        return Ok(comments);
    }
}

public record CreateShareRequest(string? Label);
