using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Data;
using proiect_dotnet.Models;
using proiect_dotnet.Services;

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

            // the image is checked on the server too: the browser check can be skipped
            if (model.Image != null)
            {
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

        // POST: /Posts/React/5  (one reaction per user: same emoji again removes it, another emoji replaces it)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> React(int id, ReactionType type)
        {
            if (!Enum.IsDefined(type)) return BadRequest();
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (post == null) return NotFound();

            var userId = _userManager.GetUserId(User)!;
            var reaction = await _context.Reactions
                .FirstOrDefaultAsync(r => r.PostId == id && r.UserId == userId);

            if (reaction == null)
            {
                _context.Reactions.Add(new Reaction { PostId = id, UserId = userId, Type = type });

                // the author is told about the FIRST reaction of a user (not when it is changed or removed)
                if (post.UserId != userId)
                {
                    var me = await _userManager.GetUserAsync(User);
                    _context.Notifications.Add(new Notification
                    {
                        UserId = post.UserId,
                        ActorId = userId,
                        Message = $"{me.ShownName()} reacted {type.Emoji()} to your post “{post.Title}”.",
                        Url = Url.Action(nameof(Details), "Posts", new { id })
                    });
                }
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
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (post == null) return NotFound();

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
                var userId = _userManager.GetUserId(User)!;
                _context.Comments.Add(new Comment { PostId = id, UserId = userId, Content = content });

                // tell the author of the post (not when he comments on his own post)
                if (post.UserId != userId)
                {
                    var me = await _userManager.GetUserAsync(User);
                    _context.Notifications.Add(new Notification
                    {
                        UserId = post.UserId,
                        ActorId = userId,
                        Message = $"{me.ShownName()} commented on your post “{post.Title}”.",
                        Url = Url.Action(nameof(Details), "Posts", new { id })
                    });
                }
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), new { id });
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
