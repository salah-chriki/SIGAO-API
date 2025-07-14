using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class NotificationsController : ControllerBase
{
    private readonly AppDbContext _context;
    public NotificationsController(AppDbContext context) => _context = context;

    [HttpGet]
     public async Task<IActionResult> Get([FromQuery] string? userId)
    {
        if (!string.IsNullOrEmpty(userId))
        {
            var notifications = await _context.Notifications
                .Where(n => n.UserId == userId)
                .ToListAsync();
            return Ok(notifications);
        }
        // If no userId is provided, return all notifications
        return Ok(await _context.Notifications.ToListAsync());
    }
    // public async Task<IActionResult> GetAll() =>
    //     Ok(await _context.Notifications.ToListAsync());

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var notification = await _context.Notifications.FindAsync(id);
        return notification == null ? NotFound() : Ok(notification);
    }


    [HttpPost]
    public async Task<IActionResult> Create(Notification notification)
    {
        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = notification.Id }, notification);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, Notification notification)
    {
        if (id != notification.Id) return BadRequest();
        _context.Entry(notification).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var notification = await _context.Notifications.FindAsync(id);
        if (notification == null) return NotFound();
        _context.Notifications.Remove(notification);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
