using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Data;
using proiect_dotnet.Models;

namespace proiect_dotnet.Controllers
{
    // No [Authorize] on the class: visitors can read the posts too.
    public class PostsController : Controller
    {
        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        private const long MaxImageSize = 5 * 1024 * 1024; // 5 MB

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;
        private readonly proiect_dotnet.Services.ContentFilter _filter;

        public PostsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment, proiect_dotnet.Services.ContentFilter filter)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
            _filter = filter;
        }

        // GET: /Posts
        public async Task<IActionResult> Index()
        {
            var posts = await _context.Posts
                .Include(p => p.User)
                .Include(p => p.Comments)
                .Include(p => p.Reactions)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(posts);
        }

        // GET: /Posts/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var post = await _context.Posts
                .Include(p => p.User)
                .Include(p => p.Comments)
                    .ThenInclude(c => c.User)
                .Include(p => p.Reactions)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (post == null)
            {
                return NotFound();
            }

            return View(post);
        }

        // GET: /Posts/Create
        [Authorize]
        public IActionResult Create()
        {
            return View(new PostFormViewModel());
        }

        // POST: /Posts/Create
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PostFormViewModel model)
        {
            // a post needs some content: text, an image, or both
            if (string.IsNullOrWhiteSpace(model.TextContent) && model.Image == null)
            {
                ModelState.AddModelError(string.Empty, "Add some text or an image to your post.");
            }

            ValidateImage(model);

            if (!ModelState.IsValid)
            {
                return View(model); // the typed text stays in the form (the file has to be chosen again)
            }

            var post = new Post
            {
                Title = model.Title,
                Subject = model.Subject,
                TextContent = string.IsNullOrWhiteSpace(model.TextContent) ? null : model.TextContent,
                UserId = _userManager.GetUserId(User)!
            };

            if (model.Image != null)
            {
                post.ImagePath = await SaveFileAsync(model.Image, "posts");
            }

            _context.Posts.Add(post);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = post.Id });
        }

        // GET: /Posts/Edit/5  (only the author)
        [Authorize]
        public async Task<IActionResult> Edit(int id)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (post == null) return NotFound();
            if (post.UserId != _userManager.GetUserId(User)) return Forbid();

            var model = new PostFormViewModel
            {
                Id = post.Id,
                Title = post.Title,
                Subject = post.Subject,
                TextContent = post.TextContent,
                CurrentImagePath = post.ImagePath
            };
            return View(model);
        }

        // POST: /Posts/Edit/5  (only the author)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PostFormViewModel model)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (post == null) return NotFound();
            // checked on the server: hiding the button in the page is not enough
            if (post.UserId != _userManager.GetUserId(User)) return Forbid();

            // the current image always comes from the database, never from the form
            model.Id = post.Id;
            model.CurrentImagePath = post.ImagePath;

            // after the edit the post must still have some content
            var keepsImage = model.Image != null || (post.ImagePath != null && !model.RemoveImage);
            if (string.IsNullOrWhiteSpace(model.TextContent) && !keepsImage)
            {
                ModelState.AddModelError(string.Empty, "Add some text or an image to your post.");
            }

            ValidateImage(model);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            post.Title = model.Title;
            post.Subject = model.Subject;
            post.TextContent = string.IsNullOrWhiteSpace(model.TextContent) ? null : model.TextContent;

            // a new image replaces the old one; the old file is deleted from the disk
            if (model.Image != null || model.RemoveImage)
            {
                DeleteFile(post.ImagePath);
                post.ImagePath = model.Image != null ? await SaveFileAsync(model.Image, "posts") : null;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = post.Id });
        }

        // POST: /Posts/Delete/5  (the author or an admin)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (post == null) return NotFound();
            if (post.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin")) return Forbid();

            DeleteFile(post.ImagePath);
            _context.Posts.Remove(post);   // its comments and reactions are deleted with it (cascade)
            await _context.SaveChangesAsync();

            TempData["Success"] = "The post was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Posts/React/5  (one reaction per user: same emoji again removes it, another emoji replaces it)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> React(int id, ReactionType type)
        {
            if (!Enum.IsDefined(type)) return BadRequest();
            if (!await _context.Posts.AnyAsync(p => p.Id == id)) return NotFound();

            var userId = _userManager.GetUserId(User)!;
            var reaction = await _context.Reactions
                .FirstOrDefaultAsync(r => r.PostId == id && r.UserId == userId);

            if (reaction == null)
            {
                _context.Reactions.Add(new Reaction { PostId = id, UserId = userId, Type = type });
            }
            else if (reaction.Type == type)
            {
                _context.Reactions.Remove(reaction);
            }
            else
            {
                reaction.Type = type;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /Posts/AddComment/5
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int id, string? content)
        {
            if (!await _context.Posts.AnyAsync(p => p.Id == id)) return NotFound();

            content = content?.Trim();
            if (string.IsNullOrEmpty(content))
            {
                TempData["CommentError"] = "Write something before sending your comment.";
            }
            else if (content.Length > 1000)
            {
                TempData["CommentError"] = "A comment can have at most 1000 characters.";
            }
            else if (_filter.IsInappropriate(content))
            {
                TempData["CommentError"] = "Your comment contains words that are not allowed on StudyHub.";
            }
            else
            {
                _context.Comments.Add(new Comment { PostId = id, UserId = _userManager.GetUserId(User)!, Content = content });
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /Posts/EditComment/5  (only the author of the comment can edit it)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditComment(int id, string? content)
        {
            var comment = await _context.Comments.FirstOrDefaultAsync(c => c.Id == id);
            if (comment == null) return NotFound();

            // checked on the server: hiding the button in the page is not enough
            if (comment.UserId != _userManager.GetUserId(User))
                return Forbid();

            content = content?.Trim();
            if (string.IsNullOrEmpty(content))
            {
                TempData["CommentError"] = "A comment cannot be empty.";
            }
            else if (content.Length > 1000)
            {
                TempData["CommentError"] = "A comment can have at most 1000 characters.";
            }
            else if (_filter.IsInappropriate(content))
            {
                TempData["CommentError"] = "Your comment contains words that are not allowed on StudyHub.";
            }
            else
            {
                comment.Content = content;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), new { id = comment.PostId });
        }

        // POST: /Posts/DeleteComment/5  (the author of the comment or an admin)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(int id)
        {
            var comment = await _context.Comments.FirstOrDefaultAsync(c => c.Id == id);
            if (comment == null) return NotFound();

            if (comment.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
                return Forbid();

            var postId = comment.PostId;
            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = postId });
        }

        // the image is checked on the server too: the browser check can be skipped
        private void ValidateImage(PostFormViewModel model)
        {
            if (model.Image == null) return;

            var extension = Path.GetExtension(model.Image.FileName).ToLowerInvariant();
            if (!AllowedImageExtensions.Contains(extension))
            {
                ModelState.AddModelError(nameof(model.Image), "Allowed images: .jpg, .jpeg, .png, .webp, .gif.");
            }
            else if (model.Image.Length > MaxImageSize)
            {
                ModelState.AddModelError(nameof(model.Image), "The image can be at most 5 MB.");
            }
        }

        // deletes a file saved by SaveFileAsync (url like /uploads/posts/abc.jpg); other paths are ignored
        private void DeleteFile(string? url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/")) return;

            var fullPath = Path.GetFullPath(Path.Combine(_environment.WebRootPath, url.TrimStart('/')));
            var uploadsRoot = Path.GetFullPath(Path.Combine(_environment.WebRootPath, "uploads"));
            if (fullPath.StartsWith(uploadsRoot) && System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }

        // saves the file in wwwroot/uploads/<folder> with a unique name and returns its URL
        private async Task<string> SaveFileAsync(IFormFile file, string folderName)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid()}{extension}";
            var folder = Path.Combine(_environment.WebRootPath, "uploads", folderName);
            Directory.CreateDirectory(folder);

            using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/{folderName}/{fileName}";
        }
    }
}
