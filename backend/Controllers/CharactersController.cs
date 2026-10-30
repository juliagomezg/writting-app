using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using writing_app.Backend.Infrastructure;
using writing_app.Backend.Models;

namespace writing_app.Backend.Controllers;

[ApiController]
public class CharactersController : ControllerBase
{
    private readonly AppDb _db;
    public CharactersController(AppDb db) => _db = db;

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
        _db.Characters.Remove(character);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}

public record CharacterRequest(string? Name, string? Role, string? Description, string? Personality, string? Backstory);
