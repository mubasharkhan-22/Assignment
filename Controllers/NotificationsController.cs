using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Assignment.Data;
using Assignment.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace Assignment.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public NotificationsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            var notifications = await _context.Notifications
                                .Include(n => n.NDCApplication)
                                .Where(n => n.ReceiverId == user.Id)
                                .OrderByDescending(n => n.CreatedAt)
                                .ToListAsync();

            ViewBag.PortalId = user.Portal_Id;
            return View(notifications);
        }

        [HttpPost]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                var unread = await _context.Notifications
                            .Where(n => n.ReceiverId == user.Id && !n.IsRead)
                            .ToListAsync();

                foreach (var n in unread) n.IsRead = true;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
