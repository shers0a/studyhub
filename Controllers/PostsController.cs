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
        private static readonly string[] AllowedVideoExtensions = { ".mp4", ".webm", ".ogg" };
        private const long MaxVideoSize = 50 * 1024 * 1024; // 50 MB
        private const long MaxRequestSize = 60 * 1024 * 1024; // video + image + text in one form

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;
        private readonly proiect_dotnet.Services.ContentFilter _filter;
        private readonly proiect_dotnet.Services.AccountDeletionService _files;   // used to delete uploaded files

        public PostsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment, proiect_dotnet.Services.ContentFilter filter,
            proiect_dotnet.Services.AccountDeletionService files)
        {
            _files = files;
            _context = context;
            _userManager = userManager;
            _environment = environment;
            _filter = filter;
        }

        // GET: /Posts
        public async Task<IActionResult> Index()
        {
            // posts of private profiles are shown only to their owner and accepted followers
            var posts = await _context.Posts
                .VisibleTo(_context, _userManager.GetUserId(User), User.IsInRole("Admin"))
                .Include(p => p.User)
                .Include(p => p.Comments)
                .Include(p => p.Reactions)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(posts);
        }

        // GET: /Posts/Feed
        // The posts of the users I follow (accepted follows only), newest first.
        [Authorize]
        public async Task<IActionResult> Feed()
        {
            var me = _userManager.GetUserId(User);

            var followedIds = _context.Follows
                .Where(f => f.FollowerId == me && f.Status == FollowStatus.Accepted)
                .Select(f => f.FollowedId);

            ViewBag.FollowingCount = await followedIds.CountAsync();

            var posts = await _context.Posts
                .Where(p => followedIds.Contains(p.UserId))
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
                .VisibleTo(_context, _userManager.GetUserId(User), User.IsInRole("Admin"))
                .Include(p => p.User)
                .Include(p => p.Comments)
                    .ThenInclude(c => c.User)
                .Include(p => p.Reactions)
                    .ThenInclude(r => r.User)      // for the list of people who reacted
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
        [RequestSizeLimit(MaxRequestSize)]                               // allows video uploads bigger than the default 28 MB
        [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
        public async Task<IActionResult> Create(PostFormViewModel model)
        {
            ValidateForm(model, null);

            if (!ModelState.IsValid)
            {
                return View(model); // the typed text stays in the form (the files have to be chosen again)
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

            await SetVideoAsync(post, model);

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
                VideoUrl = post.VideoUrl,
                CurrentImagePath = post.ImagePath,
                CurrentVideoPath = post.VideoPath
            };
            return View(model);
        }

        // POST: /Posts/Edit/5  (only the author)
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxRequestSize)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
        public async Task<IActionResult> Edit(int id, PostFormViewModel model)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (post == null) return NotFound();
            // checked on the server: hiding the button in the page is not enough
            if (post.UserId != _userManager.GetUserId(User)) return Forbid();

            // the current files always come from the database, never from the form
            model.Id = post.Id;
            model.CurrentImagePath = post.ImagePath;
            model.CurrentVideoPath = post.VideoPath;

            ValidateForm(model, post);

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
                _files.DeleteUploadedFile(post.ImagePath);
                post.ImagePath = model.Image != null ? await SaveFileAsync(model.Image, "posts") : null;
            }

            await SetVideoAsync(post, model);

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

            _files.DeleteUploadedFile(post.ImagePath);
            _files.DeleteUploadedFile(post.VideoPath);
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

            // only the two columns needed (lighter than loading the whole post)
            var post = await _context.Posts
                .VisibleTo(_context, _userManager.GetUserId(User), User.IsInRole("Admin"))
                .Where(p => p.Id == id)
                .Select(p => new { p.UserId, p.Title })
                .FirstOrDefaultAsync();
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

            // called from the page with fetch (no reload): answer with the new counts
            if (Request.Headers["X-Requested-With"] == "fetch")
            {
                var counts = await _context.Reactions
                    .Where(r => r.PostId == id)
                    .GroupBy(r => r.Type)
                    .Select(g => new { Type = g.Key, Count = g.Count() })
                    .ToListAsync();
                var people = await _context.Reactions
                    .Where(r => r.PostId == id)
                    .OrderByDescending(r => r.CreatedAt)
                    .Select(r => new { r.UserId, Name = r.User!.DisplayName ?? r.User.UserName, r.User.AvatarUrl, r.Type })
                    .ToListAsync();
                var mine = await _context.Reactions
                    .Where(r => r.PostId == id && r.UserId == userId)
                    .Select(r => (ReactionType?)r.Type)
                    .FirstOrDefaultAsync();

                return Json(new
                {
                    counts = Enum.GetValues<ReactionType>()
                        .ToDictionary(t => t.ToString(), t => counts.FirstOrDefault(c => c.Type == t)?.Count ?? 0),
                    mine = mine?.ToString(),
                    people = people.Select(p => new
                    {
                        name = p.Name,
                        emoji = p.Type.Emoji(),
                        avatar = p.AvatarUrl,
                        url = Url.Action("Details", "Profiles", new { id = p.UserId })
                    })
                });
            }

            // without JavaScript: the old behavior (reload the page)
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /Posts/AddComment/5
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int id, string? content)
        {
            var post = await _context.Posts
                .VisibleTo(_context, _userManager.GetUserId(User), User.IsInRole("Admin"))
                .FirstOrDefaultAsync(p => p.Id == id);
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

        // Checks done on the server for Create and Edit (the browser checks can be skipped).
        // existing = the post being edited, or null when creating a new post.
        private void ValidateForm(PostFormViewModel model, Post? existing)
        {
            if (model.Image != null)
            {
                var extension = Path.GetExtension(model.Image.FileName).ToLowerInvariant();
                if (!AllowedImageExtensions.Contains(extension))
                    ModelState.AddModelError(nameof(model.Image), "Allowed images: .jpg, .jpeg, .png, .webp, .gif.");
                else if (model.Image.Length > MaxImageSize)
                    ModelState.AddModelError(nameof(model.Image), "The image can be at most 5 MB.");
            }

            if (model.Video != null)
            {
                var extension = Path.GetExtension(model.Video.FileName).ToLowerInvariant();
                if (!AllowedVideoExtensions.Contains(extension))
                    ModelState.AddModelError(nameof(model.Video), "Allowed videos: .mp4, .webm, .ogg.");
                else if (model.Video.Length > MaxVideoSize)
                    ModelState.AddModelError(nameof(model.Video), "The video can be at most 50 MB.");
            }

            var hasLink = !string.IsNullOrWhiteSpace(model.VideoUrl);
            if (hasLink && YouTube.GetVideoId(model.VideoUrl) == null)
                ModelState.AddModelError(nameof(model.VideoUrl), "Paste a YouTube video link, e.g. https://www.youtube.com/watch?v=...");
            if (hasLink && model.Video != null)
                ModelState.AddModelError(nameof(model.VideoUrl), "Add either a video file or a YouTube link, not both.");

            // a post needs some content: text, an image or a video
            var hasImage = model.Image != null || (existing?.ImagePath != null && !model.RemoveImage);
            var hasVideo = model.Video != null || hasLink || (existing?.VideoPath != null && !model.RemoveVideo);
            if (string.IsNullOrWhiteSpace(model.TextContent) && !hasImage && !hasVideo)
                ModelState.AddModelError(string.Empty, "Add some text, an image or a video to your post.");
        }

        // A post has at most one video: an uploaded file OR a YouTube link.
        private async Task SetVideoAsync(Post post, PostFormViewModel model)
        {
            if (model.Video != null)
            {
                _files.DeleteUploadedFile(post.VideoPath);   // a new file replaces the old one
                post.VideoPath = await SaveFileAsync(model.Video, "videos");
                post.VideoUrl = null;
            }
            else if (!string.IsNullOrWhiteSpace(model.VideoUrl))
            {
                _files.DeleteUploadedFile(post.VideoPath);   // the link replaces an uploaded video
                post.VideoPath = null;
                post.VideoUrl = $"https://www.youtube.com/watch?v={YouTube.GetVideoId(model.VideoUrl)}";
            }
            else
            {
                post.VideoUrl = null;                        // the link field was left empty
                if (model.RemoveVideo)
                {
                    _files.DeleteUploadedFile(post.VideoPath);
                    post.VideoPath = null;
                }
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
