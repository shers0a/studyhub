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
                // Every word typed must appear somewhere in the name: "Ion" finds "Ionescu Maria",
                // and "Maria Ionescu" finds "Ionescu Maria" too. ILIKE = case-insensitive LIKE.
                var words = search.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                  .Take(5);
                foreach (var word in words)
                {
                    var pattern = "%" + word.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
                    query = query.Where(u => EF.Functions.ILike(u.DisplayName, pattern)
                                          || (u.UserName != null && EF.Functions.ILike(u.UserName, pattern)));
                }
                // ILIKE = case-insensitive LIKE (PostgreSQL is case-sensitive by default).
                var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
                query = query.Where(u => EF.Functions.ILike(u.DisplayName, pattern)
                                      || (u.UserName != null && EF.Functions.ILike(u.UserName, pattern)));
            }

            var model = new SearchResultsViewModel
            {
                Search = search,
                Students = await query.OrderBy(u => u.DisplayName).Take(50).ToListAsync()
            };

            // Materials (posts) and study groups are searched with the same text.
            if (!string.IsNullOrWhiteSpace(search))
            {
                var like = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

                model.Materials = await _context.Posts
                    .Include(p => p.User)
                    .Include(p => p.Comments)
                    .Where(p => EF.Functions.ILike(p.Title, like)
                             || EF.Functions.ILike(p.Subject, like)
                             || (p.TextContent != null && EF.Functions.ILike(p.TextContent, like)))
                    .OrderByDescending(p => p.CreatedAt)
                    .Take(50)
                    .ToListAsync();

                model.Groups = await _context.StudyGroups
                    .Include(g => g.Memberships)
                    .Where(g => EF.Functions.ILike(g.Name, like)
                             || EF.Functions.ILike(g.Subject, like)
                             || EF.Functions.ILike(g.Description, like))
                    .OrderByDescending(g => g.CreatedAt)
                    .Take(50)
                    .ToListAsync();
            }

            return View(model);
        }

        // GET: /Profiles/Details/{id}   (public: also available to visitors who are not logged in)
        [AllowAnonymous]
        public async Task<IActionResult> Details(string id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            var currentId = _userManager.GetUserId(User);
            ViewBag.IsMe = currentId == id;
            var myFollow = currentId == null ? null : await _context.Follows
                .FirstOrDefaultAsync(f => f.FollowerId == currentId && f.FollowedId == id);
            ViewBag.IsFollowing = myFollow?.Status == FollowStatus.Accepted;
            ViewBag.IsPending = myFollow?.Status == FollowStatus.Pending;
            ViewBag.FollowersCount = await _context.Follows
                .CountAsync(f => f.FollowedId == id && f.Status == FollowStatus.Accepted);
            ViewBag.FollowingCount = await _context.Follows
                .CountAsync(f => f.FollowerId == id && f.Status == FollowStatus.Accepted);
            return View(user);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Follow(string id)
        {
            var currentId = _userManager.GetUserId(User)!;
            if (currentId == id) return BadRequest();                      // can't follow yourself
            var target = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (target == null) return NotFound();

            var exists = await _context.Follows.AnyAsync(f => f.FollowerId == currentId && f.FollowedId == id);
            if (!exists)
            {
                var me = await _userManager.GetUserAsync(User);
                var myName = string.IsNullOrWhiteSpace(me?.DisplayName) ? me?.UserName : me!.DisplayName;

                if (target.IsPrivate)
                {
                    // private profile: the owner has to accept the request
                    _context.Follows.Add(new Follow { FollowerId = currentId, FollowedId = id, Status = FollowStatus.Pending });
                    _context.Notifications.Add(new Notification
                    {
                        UserId = id,
                        Message = $"{myName} wants to follow you.",
                        Url = Url.Action(nameof(Requests), "Profiles")
                    });
                }
                else
                {
                    _context.Follows.Add(new Follow { FollowerId = currentId, FollowedId = id, Status = FollowStatus.Accepted });
                    _context.Notifications.Add(new Notification
                    {
                        UserId = id,
                        Message = $"{myName} started following you.",
                        Url = Url.Action(nameof(Details), "Profiles", new { id = currentId })
                    });
                }
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: /Profiles/Requests  - the follow requests I received (only possible when my profile is private)
        public async Task<IActionResult> Requests()
        {
            var currentId = _userManager.GetUserId(User)!;
            var requests = await _context.Follows
                .Include(f => f.Follower)
                .Where(f => f.FollowedId == currentId && f.Status == FollowStatus.Pending)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();
            return View(requests);
        }

        // POST: /Profiles/AcceptRequest?followerId=...
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AcceptRequest(string followerId)
        {
            var currentId = _userManager.GetUserId(User)!;
            var follow = await _context.Follows.FirstOrDefaultAsync(f =>
                f.FollowerId == followerId && f.FollowedId == currentId && f.Status == FollowStatus.Pending);
            if (follow == null) return RedirectToAction(nameof(Requests));

            follow.Status = FollowStatus.Accepted;
            var me = await _userManager.GetUserAsync(User);
            var myName = string.IsNullOrWhiteSpace(me?.DisplayName) ? me?.UserName : me!.DisplayName;
            _context.Notifications.Add(new Notification
            {
                UserId = followerId,
                Message = $"{myName} accepted your follow request.",
                Url = Url.Action(nameof(Details), "Profiles", new { id = currentId })
            });
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Requests));
        }

        // POST: /Profiles/DeclineRequest?followerId=...  (the requester is not notified)
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeclineRequest(string followerId)
        {
            var currentId = _userManager.GetUserId(User)!;
            var follow = await _context.Follows.FirstOrDefaultAsync(f =>
                f.FollowerId == followerId && f.FollowedId == currentId && f.Status == FollowStatus.Pending);
            if (follow != null)
            {
                _context.Follows.Remove(follow);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Requests));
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