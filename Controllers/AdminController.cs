using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Data;
using proiect_dotnet.Models;
using proiect_dotnet.Services;

namespace proiect_dotnet.Controllers
{
    // Every action in this controller is available ONLY to users in the Admin role.
    [Authorize(Roles = Roles.Admin)]
    public class AdminController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _db;
        private readonly AccountDeletionService _deletion;
        private readonly ModerationService _moderation;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext db,
            AccountDeletionService deletion,
            ModerationService moderation)
        {
            _userManager = userManager;
            _db = db;
            _deletion = deletion;
            _moderation = moderation;
        }

        // GET: /Admin  (dashboard)
        public IActionResult Index()
        {
            return View();
        }

        // GET: /Admin/Posts  (all posts, newest first)
        public async Task<IActionResult> Posts()
        {
            var posts = await _db.Posts
                .Include(p => p.User)
                .Include(p => p.Comments)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
            return View(posts);
        }

        // GET: /Admin/Comments  (all comments, newest first)
        public async Task<IActionResult> Comments()
        {
            var comments = await _db.Comments
                .Include(c => c.User)
                .Include(c => c.Post)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
            return View(comments);
        }

        // POST: /Admin/RemoveComment/5
        // penalize = true: the author also gets a violation (like for a post).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveComment(int id, bool penalize = true)
        {
            var comment = await _db.Comments.FirstOrDefaultAsync(c => c.Id == id);
            if (comment == null) return NotFound();

            var author = await _userManager.FindByIdAsync(comment.UserId);

            _db.Comments.Remove(comment);
            await _db.SaveChangesAsync();

            if (author == null || !penalize)
            {
                TempData["Success"] = "Comment removed.";
            }
            else
            {
                var result = await _moderation.RegisterViolationAsync(author);
                TempData["Success"] = result.AdminMessage;
            }

            return RedirectToAction(nameof(Comments));
        }

        // GET: /Admin/Users
        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users.OrderBy(u => u.CreatedAt).ToListAsync();
            var rows = new List<AdminUserViewModel>();

            foreach (var user in users)
            {
                rows.Add(new AdminUserViewModel
                {
                    Id = user.Id,
                    DisplayName = string.IsNullOrWhiteSpace(user.DisplayName) ? "(no name)" : user.DisplayName,
                    Email = user.Email ?? string.Empty,
                    CreatedAt = user.CreatedAt,
                    IsAdmin = await _userManager.IsInRoleAsync(user, Roles.Admin),
                    ViolationCount = user.ViolationCount,
                    TimesBanned = user.TimesBanned,
                    BannedUntil = user.LockoutEnd > DateTimeOffset.UtcNow ? user.LockoutEnd : null
                });
            }
            return View(rows);
        }

        // POST: /Admin/ToggleAdmin/5  - promotes a User to Admin or demotes an Admin to User
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleAdmin(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            // An admin cannot remove their own admin role (avoids locking everyone out).
            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] = "You cannot change your own role.";
                return RedirectToAction(nameof(Users));
            }

            if (await _userManager.IsInRoleAsync(user, Roles.Admin))
            {
                await _userManager.RemoveFromRoleAsync(user, Roles.Admin);
                await _userManager.AddToRoleAsync(user, Roles.User);
                TempData["Success"] = $"{user.Email} is now a regular user.";
            }
            else
            {
                await _userManager.RemoveFromRoleAsync(user, Roles.User);
                await _userManager.AddToRoleAsync(user, Roles.Admin);
                TempData["Success"] = $"{user.Email} is now an administrator.";
            }
            return RedirectToAction(nameof(Users));
        }

        // POST: /Admin/DeleteUser/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Users));
            }

            var email = user.Email;
            try
            {
                // Deletes the account and all its data. Chat messages stay, shown as "This account has been deleted".
                var result = await _deletion.DeleteAccountAsync(user);
                if (result.Succeeded)
                    TempData["Success"] = $"User {email} was deleted.";
                else
                    TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "The user could not be deleted because of a database error. Nothing was changed.";
            }
            return RedirectToAction(nameof(Users));
        }

        // POST: /Admin/RemovePost/5
        // Takes an inappropriate post down and gives its author a violation
        // (3 violations = temporary ban; one more after the ban = account deleted).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePost(int id, string? returnUrl, bool penalize = true)
        {
            var post = await _db.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (post == null) return NotFound();

            var author = await _userManager.FindByIdAsync(post.UserId);

            _deletion.DeleteUploadedFile(post.ImagePath);
            _deletion.DeleteUploadedFile(post.VideoPath);
            _db.Posts.Remove(post);   // its comments and reactions are deleted with it
            await _db.SaveChangesAsync();

            if (author == null || !penalize)
            {
                TempData["Success"] = "Post removed.";
            }
            else
            {
                var result = await _moderation.RegisterViolationAsync(author);
                TempData["Success"] = result.AdminMessage;
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction(nameof(Posts));
        }
    }
}
