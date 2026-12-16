using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Data;
using proiect_dotnet.Models;
using proiect_dotnet.Services;

namespace proiect_dotnet.Controllers
{
    // Only logged-in users can see and edit their profile.
    [Authorize]
    public class ProfileController : Controller
    {
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxAvatarSize = 2 * 1024 * 1024; // 2 MB

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly AccountDeletionService _deletion;
        private readonly IWebHostEnvironment _environment;
        private readonly ApplicationDbContext _context;

        public ProfileController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            AccountDeletionService deletion,
            IWebHostEnvironment environment,
            ApplicationDbContext context)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
            _deletion = deletion;
            _environment = environment;
        }

        // GET: /Profile
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // accepted follows only (pending requests don't count)
            ViewBag.FollowersCount = await _context.Follows
                .CountAsync(f => f.FollowedId == user.Id && f.Status == FollowStatus.Accepted);
            ViewBag.FollowingCount = await _context.Follows
                .CountAsync(f => f.FollowerId == user.Id && f.Status == FollowStatus.Accepted);
            return View(user);
        }

        // GET: /Profile/Edit
        public async Task<IActionResult> Edit()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            var model = new ProfileViewModel
            {
                DisplayName = user.DisplayName,
                Bio = user.Bio,
                StudyProgram = user.StudyProgram,
                StudyYear = user.StudyYear,
                IsPrivate = user.IsPrivate,
                CurrentAvatarUrl = user.AvatarUrl
            };
            return View(model);
        }

        // POST: /Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Server-side validation of the uploaded picture.
            if (model.AvatarFile != null)
            {
                var extension = Path.GetExtension(model.AvatarFile.FileName).ToLowerInvariant();
                if (!AllowedExtensions.Contains(extension))
                    ModelState.AddModelError(nameof(model.AvatarFile), "Only .jpg, .jpeg, .png and .webp images are allowed.");
                else if (model.AvatarFile.Length > MaxAvatarSize)
                    ModelState.AddModelError(nameof(model.AvatarFile), "The image must be smaller than 2 MB.");
            }

            // The profile picture is required too: either the one already saved or a new upload.
            if (model.AvatarFile == null && string.IsNullOrEmpty(user.AvatarUrl))
                ModelState.AddModelError(nameof(model.AvatarFile), "A profile picture is required.");

            if (!ModelState.IsValid)
            {
                model.CurrentAvatarUrl = user.AvatarUrl;
                return View(model);
            }

            if (model.AvatarFile != null)
            {
                var extension = Path.GetExtension(model.AvatarFile.FileName).ToLowerInvariant();
                var fileName = $"{Guid.NewGuid()}{extension}"; // unique name, avoids overwriting
                var folder = Path.Combine(_environment.WebRootPath, "uploads", "avatars");
                Directory.CreateDirectory(folder);

                using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
                {
                    await model.AvatarFile.CopyToAsync(stream);
                }
                user.AvatarUrl = $"/uploads/avatars/{fileName}";
            }

            user.DisplayName = model.DisplayName.Trim();
            user.Bio = model.Bio!.Trim();
            user.StudyProgram = model.StudyProgram!.Trim();
            user.StudyYear = model.StudyYear;
            user.IsPrivate = model.IsPrivate;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                model.CurrentAvatarUrl = user.AvatarUrl;
                return View(model);
            }

            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Profile/DeleteAccount  - the user deletes his own account and ALL his data.
        // His chat messages stay in the groups, shown as "This account has been deleted".
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccount(string? password)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            // Admins are not deleted from here (the site must always keep an administrator).
            if (await _userManager.IsInRoleAsync(user, Roles.Admin))
            {
                TempData["Error"] = "Administrator accounts cannot be deleted from the profile page.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrEmpty(password) || !await _userManager.CheckPasswordAsync(user, password))
            {
                TempData["Error"] = "Wrong password. Your account was not deleted.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _deletion.DeleteAccountAsync(user);
            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Index));
            }

            await _signInManager.SignOutAsync();
            TempData["Success"] = "Your account and your data were deleted.";
            return RedirectToAction("Index", "Home");
        }
    }
}
