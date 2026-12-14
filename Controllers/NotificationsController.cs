using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Data;
using proiect_dotnet.Models;

namespace proiect_dotnet.Controllers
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

        // GET: /Notifications  - the latest ones; the unread ones are marked as read after being shown.
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User)!;
            var list = await _context.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(50)
                .ToListAsync();

            ViewBag.PendingRequests = await _context.Follows
                .CountAsync(f => f.FollowedId == userId && f.Status == FollowStatus.Pending);

            // The view needs to know which ones were unread, so copy that before saving.
            ViewBag.UnreadIds = list.Where(n => !n.IsRead).Select(n => n.Id).ToHashSet();

            foreach (var n in list.Where(n => !n.IsRead)) n.IsRead = true;
            await _context.SaveChangesAsync();

            return View(list);
        }

        // POST: /Notifications/Clear
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Clear()
        {
            var userId = _userManager.GetUserId(User)!;
            await _context.Notifications.Where(n => n.UserId == userId).ExecuteDeleteAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
