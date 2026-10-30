using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using writing_app.Backend.Infrastructure;
using writing_app.Backend.Models;

namespace writing_app.Backend.Controllers;

[ApiController]
public class CharactersController : ControllerBase
{
    private readonly AppDb _db;
    private readonly IWebHostEnvironment _env;

    public CharactersController(AppDb db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private string ImagesDir
    {
        get
        {
            var dataDir = Environment.GetEnvironmentVariable("DIANA_DATA_DIR") ?? _env.ContentRootPath;
            var dir = Path.Combine(dataDir, "uploads", "characters");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    [HttpGet("api/projects/{projectId}/characters")]
    public async Task<IActionResult> List(Guid projectId, CancellationToken ct)
    {
        var characters = await _db.Characters
            .Where(c => c.ProjectId == projectId)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);
        return Ok(characters);
    }

    [HttpPost("api/projects/{projectId}/characters")]
    public async Task<IActionResult> Create(Guid projectId, [FromBody] CharacterRequest req, CancellationToken ct)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct)) return NotFound();
        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { error = "El nombre es obligatorio." });

        var character = new Character
        {
            ProjectId = projectId,
            Name = req.Name.Trim(),
            Role = req.Role?.Trim(),
            Description = req.Description?.Trim(),
            Personality = req.Personality?.Trim(),
            Backstory = req.Backstory?.Trim()
        };
        _db.Characters.Add(character);
        await _db.SaveChangesAsync(ct);
        return Ok(character);
    }

    [HttpPut("api/characters/{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] CharacterRequest req, CancellationToken ct)
    {
        var character = await _db.Characters.FindAsync([id], ct);
        if (character is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(req.Name)) character.Name = req.Name.Trim();
        character.Role = req.Role?.Trim();
        character.Description = req.Description?.Trim();
        character.Personality = req.Personality?.Trim();
        character.Backstory = req.Backstory?.Trim();
        character.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(character);
    }

    [HttpDelete("api/characters/{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var character = await _db.Characters.FindAsync([id], ct);
        if (character is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(character.ImagePath) && System.IO.File.Exists(character.ImagePath))
            System.IO.File.Delete(character.ImagePath);

        _db.Characters.Remove(character);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("api/characters/{id}/image")]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> UploadImage(Guid id, IFormFile file, CancellationToken ct)
    {
        var character = await _db.Characters.FindAsync([id], ct);
        if (character is null) return NotFound();
        if (file is null || file.Length == 0) return BadRequest(new { error = "Imagen requerida." });

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp" or ".gif"))
            return BadRequest(new { error = "Formato de imagen no permitido." });

        if (!string.IsNullOrWhiteSpace(character.ImagePath) && System.IO.File.Exists(character.ImagePath))
            System.IO.File.Delete(character.ImagePath);

        var filePath = Path.Combine(ImagesDir, $"{character.Id}{ext}");
        await using (var stream = System.IO.File.Create(filePath))
            await file.CopyToAsync(stream, ct);

        character.ImagePath = filePath;
        character.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return Ok(character);
    }

    [HttpGet("api/characters/{id}/image")]
    public async Task<IActionResult> GetImage(Guid id, CancellationToken ct)
    {
        var character = await _db.Characters.FindAsync([id], ct);
        if (character is null || string.IsNullOrWhiteSpace(character.ImagePath) || !System.IO.File.Exists(character.ImagePath))
            return NotFound();

        var ext = Path.GetExtension(character.ImagePath).ToLowerInvariant();
        var contentType = ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            _ => "application/octet-stream"
        };
        return PhysicalFile(character.ImagePath, contentType);
    }
}

public record CharacterRequest(string? Name, string? Role, string? Description, string? Personality, string? Backstory);
