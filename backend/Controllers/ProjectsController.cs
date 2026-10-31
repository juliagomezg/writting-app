using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using writing_app.Backend.Infrastructure;
using writing_app.Backend.Models;

namespace writing_app.Backend.Controllers;

[ApiController]
[Route("api/projects")]
public class ProjectsController : ControllerBase
{
    private readonly AppDb _db;
    public ProjectsController(AppDb db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var projects = await _db.Projects
            .OrderByDescending(p => p.UpdatedAt)
            .ToListAsync(ct);
        return Ok(projects);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ProjectRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Title))
            return BadRequest(new { error = "El título es obligatorio." });

        var project = new Project
        {
            Title = req.Title.Trim(),
            Description = req.Description?.Trim(),
            Genre = req.Genre?.Trim(),
            WordGoal = req.WordGoal is > 0 ? req.WordGoal : null,
            Color = req.Color
        };
        _db.Projects.Add(project);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = project.Id }, project);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var project = await _db.Projects.FindAsync([id], ct);
        if (project is null) return NotFound();
        return Ok(project);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] ProjectRequest req, CancellationToken ct)
    {
        var project = await _db.Projects.FindAsync([id], ct);
        if (project is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(req.Title)) project.Title = req.Title.Trim();
        project.Description = req.Description?.Trim();
        project.Genre = req.Genre?.Trim();
        project.WordGoal = req.WordGoal is > 0 ? req.WordGoal : null;
        if (req.Color is not null) project.Color = req.Color;
        project.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(project);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var project = await _db.Projects.FindAsync([id], ct);
        if (project is null) return NotFound();

        _db.Notes.RemoveRange(await _db.Notes.Where(n => n.ProjectId == id).ToListAsync(ct));
        _db.Characters.RemoveRange(await _db.Characters.Where(c => c.ProjectId == id).ToListAsync(ct));
        _db.References.RemoveRange(await _db.References.Where(r => r.ProjectId == id).ToListAsync(ct));
        _db.Chapters.RemoveRange(await _db.Chapters.Where(c => c.ProjectId == id).ToListAsync(ct));

        var audioNotes = await _db.AudioNotes.Where(a => a.ProjectId == id).ToListAsync(ct);
        foreach (var audio in audioNotes)
        {
            if (System.IO.File.Exists(audio.FilePath))
                System.IO.File.Delete(audio.FilePath);
        }
        _db.AudioNotes.RemoveRange(audioNotes);

        _db.Projects.Remove(project);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("{id}/stats")]
    public async Task<IActionResult> Stats(Guid id, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == id, ct)) return NotFound();

        var wordCount = await _db.Chapters.Where(c => c.ProjectId == id).SumAsync(c => c.WordCount, ct);

        return Ok(new
        {
            notes = await _db.Notes.CountAsync(n => n.ProjectId == id, ct),
            characters = await _db.Characters.CountAsync(c => c.ProjectId == id, ct),
            references = await _db.References.CountAsync(r => r.ProjectId == id, ct),
            audioNotes = await _db.AudioNotes.CountAsync(a => a.ProjectId == id, ct),
            chapters = await _db.Chapters.CountAsync(c => c.ProjectId == id, ct),
            wordCount
        });
    }

    [HttpGet("{id}/manuscript")]
    public async Task<IActionResult> Manuscript(Guid id, CancellationToken ct)
    {
        var project = await _db.Projects.FindAsync([id], ct);
        if (project is null) return NotFound();

        var chapters = await _db.Chapters
            .Where(c => c.ProjectId == id)
            .OrderBy(c => c.Order)
            .Select(c => new { c.Id, c.Title, c.Content, c.Order, c.WordCount })
            .ToListAsync(ct);

        return Ok(new { project.Title, project.Genre, chapters });
    }

    [HttpGet("{id}/export/md")]
    public async Task<IActionResult> ExportMd(Guid id, CancellationToken ct)
    {
        var project = await _db.Projects.FindAsync([id], ct);
        if (project is null) return NotFound();

        var chapters = await _db.Chapters
            .Where(c => c.ProjectId == id)
            .OrderBy(c => c.Order)
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine($"# {project.Title}");
        var meta = new[] { project.Genre, project.Description }
            .Where(s => !string.IsNullOrWhiteSpace(s));
        if (meta.Any()) sb.AppendLine(string.Join(" · ", meta));
        sb.AppendLine();

        foreach (var ch in chapters)
        {
            sb.AppendLine($"## Capítulo {ch.Order}: {ch.Title}");
            sb.AppendLine();
            if (!string.IsNullOrWhiteSpace(ch.Content))
                sb.AppendLine(ch.Content);
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();
        }

        var safeTitle = string.Concat(project.Title.Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
        if (string.IsNullOrWhiteSpace(safeTitle)) safeTitle = "proyecto";

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/markdown; charset=utf-8", $"{safeTitle}.md");
    }

    [HttpGet("{id}/export/txt")]
    public async Task<IActionResult> ExportTxt(Guid id, CancellationToken ct)
    {
        var project = await _db.Projects.FindAsync([id], ct);
        if (project is null) return NotFound();

        var chapters = await _db.Chapters
            .Where(c => c.ProjectId == id)
            .OrderBy(c => c.Order)
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine(project.Title.ToUpperInvariant());
        if (!string.IsNullOrWhiteSpace(project.Genre))
            sb.AppendLine(project.Genre);
        if (!string.IsNullOrWhiteSpace(project.Description))
        {
            sb.AppendLine();
            sb.AppendLine(project.Description);
        }
        sb.AppendLine();
        sb.AppendLine(new string('─', 50));

        foreach (var ch in chapters)
        {
            sb.AppendLine();
            sb.AppendLine($"Capítulo {ch.Order}: {ch.Title}");
            sb.AppendLine(new string('─', 30));
            sb.AppendLine();
            if (!string.IsNullOrWhiteSpace(ch.Content))
                sb.AppendLine(ch.Content);
            sb.AppendLine();
        }

        var safeTitle = string.Concat(project.Title.Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
        if (string.IsNullOrWhiteSpace(safeTitle)) safeTitle = "proyecto";
        var fileName = $"{safeTitle}.txt";

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/plain; charset=utf-8", fileName);
    }
}

public record ProjectRequest(string? Title, string? Description, string? Genre, int? WordGoal, string? Color);
