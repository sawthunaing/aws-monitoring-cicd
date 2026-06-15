using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LabApp.Data;
using LabApp.Models;
 
namespace LabApp.Controllers;
 
[ApiController]
[Route("api/[controller]")]
public class NotesController : ControllerBase
{
    private readonly AppDbContext _db;
    public NotesController(AppDbContext db) => _db = db;
 
    [HttpGet]
    public async Task<IEnumerable<WeatherNote>> Get() =>
        await _db.WeatherNotes.OrderByDescending(n => n.RecordedAt).ToListAsync();
 
    [HttpPost]
    public async Task<IActionResult> Post(WeatherNote note)
    {
        _db.WeatherNotes.Add(note);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = note.Id }, note);
    }
 
    // --- Test endpoints to exercise the error-rate dashboard ---
 
    // Always throws -> returns HTTP 500 (counts as 5xx)
    [HttpGet("error")]
    public IActionResult ThrowError() =>
        throw new Exception("Intentional test error for monitoring");
 
    // Returns a status code you pass in, e.g. /api/notes/status/503
    [HttpGet("status/{code:int}")]
    public IActionResult ReturnStatus(int code) =>
        StatusCode(code, new { requested = code });
}
 