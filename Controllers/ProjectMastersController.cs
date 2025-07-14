using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class ProjectMastersController : ControllerBase
{
    private readonly AppDbContext _context;
    public ProjectMastersController(AppDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _context.ProjectMasters.ToListAsync());

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var master = await _context.ProjectMasters.FindAsync(id);
        return master == null ? NotFound() : Ok(master);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ProjectMaster master)
    {
        _context.ProjectMasters.Add(master);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = master.Id }, master);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, ProjectMaster master)
    {
        if (id != master.Id) return BadRequest();
        _context.Entry(master).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var master = await _context.ProjectMasters.FindAsync(id);
        if (master == null) return NotFound();
        _context.ProjectMasters.Remove(master);
        await _context.SaveChangesAsync();
        return NoContent();
    }
} 