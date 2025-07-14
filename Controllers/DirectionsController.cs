using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class DirectionsController : ControllerBase
{
    private readonly AppDbContext _context;
    public DirectionsController(AppDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _context.Directions.ToListAsync());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var direction = await _context.Directions.FindAsync(id);
        return direction == null ? NotFound() : Ok(direction);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Direction direction)
    {
        _context.Directions.Add(direction);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = direction.Id }, direction);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, Direction direction)
    {
        if (id != direction.Id) return BadRequest();
        _context.Entry(direction).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var direction = await _context.Directions.FindAsync(id);
        if (direction == null) return NotFound();
        _context.Directions.Remove(direction);
        await _context.SaveChangesAsync();
        return NoContent();
    }
} 