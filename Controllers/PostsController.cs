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

        public PostsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        // GET: /Posts
        public async Task<IActionResult> Index()
        {
            var posts = await _context.Posts
                .Include(p => p.User)
                .Include(p => p.Comments)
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
