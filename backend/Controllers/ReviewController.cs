using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using writing_app.Backend.Infrastructure;
using writing_app.Backend.Models;

namespace writing_app.Backend.Controllers;

[ApiController]
[Route("api/review")]
public class ReviewController : ControllerBase
{
    private readonly AppDb _db;
    public ReviewController(AppDb db) => _db = db;

    [HttpGet("{token}")]
    public async Task<IActionResult> GetDraft(string token, CancellationToken ct)
    {
        var share = await _db.SharedDrafts
            .FirstOrDefaultAsync(s => s.Token == token && s.IsActive, ct);
        if (share is null) return NotFound(new { error = "Este borrador no existe o ya no está disponible." });

        var project = await _db.Projects.FindAsync([share.ProjectId], ct);
        if (project is null) return NotFound();

        var chapters = await _db.Chapters
            .Where(c => c.ProjectId == share.ProjectId)
            .OrderBy(c => c.Order)
            .Select(c => new { c.Order, c.Title, c.Content, c.WordCount })
            .ToListAsync(ct);

        return Ok(new
        {
            projectTitle = project.Title,
            genre = project.Genre,
            share.Label,
            share.CreatedAt,
            chapters,
        });
    }

    [HttpPost("{token}/comments")]
    public async Task<IActionResult> AddComment(string token, [FromBody] AddCommentRequest req, CancellationToken ct)
    {
        var share = await _db.SharedDrafts
            .FirstOrDefaultAsync(s => s.Token == token && s.IsActive, ct);
        if (share is null) return NotFound(new { error = "Este borrador no existe o ya no está disponible." });

        if (string.IsNullOrWhiteSpace(req.ReviewerName))
            return BadRequest(new { error = "El nombre es obligatorio." });
        if (string.IsNullOrWhiteSpace(req.Content))
            return BadRequest(new { error = "El comentario no puede estar vacío." });
        if (req.ReviewerName.Length > 100)
            return BadRequest(new { error = "El nombre es demasiado largo." });
        if (req.Content.Length > 3000)
            return BadRequest(new { error = "El comentario es demasiado largo (máx. 3000 caracteres)." });

        var comment = new DraftComment
        {
            SharedDraftId = share.Id,
            ReviewerName = req.ReviewerName.Trim(),
            Content = req.Content.Trim(),
        };
        _db.DraftComments.Add(comment);
        await _db.SaveChangesAsync(ct);
        return Ok(comment);
    }
}

public record AddCommentRequest(string? ReviewerName, string? Content);
