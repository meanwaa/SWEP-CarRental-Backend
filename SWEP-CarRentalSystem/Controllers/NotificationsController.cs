using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SWEP_CarRentalSystem.Data;

namespace SWEP_CarRentalSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly CarRentalDbContext _context;

        public NotificationsController(CarRentalDbContext context)
        {
            _context = context;
        }

        [HttpGet("customer/{customerId}")]
        public async Task<IActionResult> GetByCustomer(int customerId)
        {
            var notifications = await _context.Notifications
                .Where(n => n.TargetCustomerId == customerId && !n.IsDeleted)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return Ok(notifications);
        }

        [HttpPut("{id}/mark-sent")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> MarkAsSent(int id)
        {
            var notification = await _context.Notifications.FindAsync(id);
            if (notification == null)
                return NotFound();

            notification.Sent = true;
            notification.SentAt = DateTime.Now;
            await _context.SaveChangesAsync();

            return Ok(notification);
        }
    }
}
