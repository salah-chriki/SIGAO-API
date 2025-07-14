using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class DivisionsController : ControllerBase
{
    private readonly AppDbContext _context;
    public DivisionsController(AppDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _context.Divisions.ToListAsync());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var division = await _context.Divisions.FindAsync(id);
        return division == null ? NotFound() : Ok(division);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Division division)
    {
        _context.Divisions.Add(division);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = division.Id }, division);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, Division division)
    {
        if (id != division.Id) return BadRequest();
        _context.Entry(division).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var division = await _context.Divisions.FindAsync(id);
        if (division == null) return NotFound();
        _context.Divisions.Remove(division);
        await _context.SaveChangesAsync();
        return NoContent();
    }
} 