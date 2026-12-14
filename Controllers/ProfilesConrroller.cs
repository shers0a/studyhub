using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Data;
using proiect_dotnet.Models;

namespace proiect_dotnet.Controllers
{
    [Authorize]
    public class ProfilesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProfilesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Profiles?search=ana   (public: also available to visitors who are not logged in)
        [AllowAnonymous]
        public async Task<IActionResult> Index(string? search)
        {
            var currentId = _userManager.GetUserId(User);
            var query = _context.Users.Where(u => u.Id != currentId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                // ILIKE = case-insensitive LIKE (PostgreSQL is case-sensitive by default).
                var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
                query = query.Where(u => EF.Functions.ILike(u.DisplayName, pattern)
                                      || (u.UserName != null && EF.Functions.ILike(u.UserName, pattern)));
            }

            var users = await query.OrderBy(u => u.DisplayName).Take(50).ToListAsync();
            ViewBag.Search = search;
            return View(users);
        }

        // GET: /Profiles/Details/{id}   (public: also available to visitors who are not logged in)
        [AllowAnonymous]
        public async Task<IActionResult> Details(string id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            var currentId = _userManager.GetUserId(User);
            ViewBag.IsMe = currentId == id;
            ViewBag.IsFollowing = await _context.Follows
                .AnyAsync(f => f.FollowerId == currentId && f.FollowedId == id);
            ViewBag.FollowersCount = await _context.Follows.CountAsync(f => f.FollowedId == id);
            ViewBag.FollowingCount = await _context.Follows.CountAsync(f => f.FollowerId == id);
            return View(user);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Follow(string id)
        {
            var currentId = _userManager.GetUserId(User)!;
            if (currentId == id) return BadRequest();                      // can't follow yourself
            if (!await _context.Users.AnyAsync(u => u.Id == id)) return NotFound();

            var exists = await _context.Follows.AnyAsync(f => f.FollowerId == currentId && f.FollowedId == id);
            if (!exists)
            {
                _context.Follows.Add(new Follow { FollowerId = currentId, FollowedId = id });
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Unfollow(string id)
        {
            var currentId = _userManager.GetUserId(User)!;
            var follow = await _context.Follows
                .FirstOrDefaultAsync(f => f.FollowerId == currentId && f.FollowedId == id);
            if (follow != null)
            {
                _context.Follows.Remove(follow);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}