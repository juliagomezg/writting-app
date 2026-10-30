using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using writing_app.Backend.Infrastructure;
using writing_app.Backend.Models;

namespace writing_app.Backend.Controllers;

[ApiController]
public class AudioNotesController : ControllerBase
{
    private readonly AppDb _db;
    private readonly IWebHostEnvironment _env;

    public AudioNotesController(AppDb db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private string UploadsDir
    {
        get
        {
            var dataDir = Environment.GetEnvironmentVariable("DIANA_DATA_DIR") ?? _env.ContentRootPath;
            var dir = Path.Combine(dataDir, "uploads", "audio");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    [HttpGet("api/projects/{projectId}/audio")]
    public async Task<IActionResult> List(Guid projectId, CancellationToken ct)
    {
        var items = await _db.AudioNotes
            .Where(a => a.ProjectId == projectId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("api/projects/{projectId}/audio")]
    [RequestSizeLimit(100 * 1024 * 1024)] // 100 MB
    public async Task<IActionResult> Upload(Guid projectId, IFormFile file, [FromForm] string? title, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct)) return NotFound();
        if (file is null || file.Length == 0) return BadRequest(new { error = "Archivo de audio requerido." });

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".mp3" or ".wav" or ".ogg" or ".m4a" or ".webm" or ".aac"))
            return BadRequest(new { error = "Formato de audio no permitido." });

        var fileName = $"{Guid.NewGuid()}{ext}";
        var filePath = Path.Combine(UploadsDir, fileName);

        await using (var stream = System.IO.File.Create(filePath))
            await file.CopyToAsync(stream, ct);

        var audioNote = new AudioNote
        {
            ProjectId = projectId,
            Title = string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(file.FileName) : title.Trim(),
            FilePath = filePath,
            OriginalFileName = file.FileName
        };
        _db.AudioNotes.Add(audioNote);
        await _db.SaveChangesAsync(ct);
        return Ok(audioNote);
    }

    [HttpGet("api/audio/{id}/file")]
    public async Task<IActionResult> GetFile(Guid id, CancellationToken ct)
    {
        var audio = await _db.AudioNotes.FindAsync([id], ct);
        if (audio is null || !System.IO.File.Exists(audio.FilePath)) return NotFound();

        var ext = Path.GetExtension(audio.FilePath).ToLowerInvariant();
        var contentType = ext switch
        {
            ".mp3" => "audio/mpeg",
            ".wav" => "audio/wav",
            ".ogg" => "audio/ogg",
            ".m4a" => "audio/mp4",
            ".webm" => "audio/webm",
            ".aac" => "audio/aac",
            _ => "application/octet-stream"
        };

        return PhysicalFile(audio.FilePath, contentType, enableRangeProcessing: true);
    }

    [HttpDelete("api/audio/{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var audio = await _db.AudioNotes.FindAsync([id], ct);
        if (audio is null) return NotFound();

        if (System.IO.File.Exists(audio.FilePath))
            System.IO.File.Delete(audio.FilePath);

        _db.AudioNotes.Remove(audio);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
