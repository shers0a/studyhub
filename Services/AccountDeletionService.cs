using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Data;
using proiect_dotnet.Models;

namespace proiect_dotnet.Services
{
    // Deletes an account together with ALL of its data.
    // The only thing that stays are the messages the user wrote in group chats: they remain
    // for the other members, but their author is shown as "This account has been deleted".
    public class AccountDeletionService
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<AccountDeletionService> _logger;

        public AccountDeletionService(
            ApplicationDbContext db,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment,
            ILogger<AccountDeletionService> logger)
        {
            _db = db;
            _userManager = userManager;
            _environment = environment;
            _logger = logger;
        }

        public async Task<IdentityResult> DeleteAccountAsync(ApplicationUser user)
        {
            var userId = user.Id;
            var files = new List<string?> { user.AvatarUrl };

            await using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                // 1. Groups moderated by this user: the oldest accepted member takes over.
                //    A group with nobody else in it is deleted (its memberships and messages go with it).
                var moderatedGroups = await _db.StudyGroups.Where(g => g.ModeratorId == userId).ToListAsync();
                foreach (var group in moderatedGroups)
                {
                    var successorId = await _db.GroupMemberships
                        .Where(m => m.GroupId == group.Id && m.UserId != userId && m.Status == MembershipStatus.ACCEPTED)
                        .OrderBy(m => m.RequestedAt)
                        .Select(m => m.UserId)
                        .FirstOrDefaultAsync();

                    if (successorId != null)
                        group.ModeratorId = successorId;
                    else
                        _db.StudyGroups.Remove(group);
                }
                await _db.SaveChangesAsync();

                // 2. Remember the uploaded files of his posts, so they can be removed from disk afterwards.
                var postFiles = await _db.Posts
                    .Where(p => p.UserId == userId)
                    .Select(p => new { p.ImagePath, p.VideoPath })
                    .ToListAsync();
                foreach (var p in postFiles)
                {
                    files.Add(p.ImagePath);
                    files.Add(p.VideoPath);
                }

                // 3. His posts (comments and reactions on them are deleted by the database), then everything else he did.
                await _db.Posts.Where(p => p.UserId == userId).ExecuteDeleteAsync();
                await _db.Comments.Where(c => c.UserId == userId).ExecuteDeleteAsync();
                await _db.Reactions.Where(r => r.UserId == userId).ExecuteDeleteAsync();
                await _db.GroupMemberships.Where(m => m.UserId == userId).ExecuteDeleteAsync();
                await _db.Follows.Where(f => f.FollowerId == userId || f.FollowedId == userId).ExecuteDeleteAsync();

                // 4. Chat messages STAY, but they no longer point to anybody.
                await _db.GroupMessages
                    .Where(m => m.UserId == userId)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.UserId, (string?)null));

                // 5. Finally the account itself (Identity removes its roles, claims and logins).
                var result = await _userManager.DeleteAsync(user);
                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();
                    return result;
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            foreach (var file in files)
                DeleteUploadedFile(file);

            return IdentityResult.Success;
        }

        // Deletes a file uploaded by users (avatar, post image/video). Never touches anything outside wwwroot.
        public void DeleteUploadedFile(string? webPath)
        {
            if (string.IsNullOrWhiteSpace(webPath) || webPath.Contains("://")) return;

            try
            {
                var root = Path.GetFullPath(_environment.WebRootPath);
                var full = Path.GetFullPath(Path.Combine(root, webPath.TrimStart('/', '\\')));
                if (full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(full))
                    File.Delete(full);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not delete uploaded file {Path}", webPath);
            }
        }
    }
}
