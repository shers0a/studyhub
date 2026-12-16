using proiect_dotnet.Data;
using proiect_dotnet.Models;

namespace proiect_dotnet.Services
{
    public static class PostVisibility
    {
        // The posts a user is allowed to see: those of public profiles, his own, and those of private
        // profiles that accepted his follow request. An admin sees everything (moderation).
        // userId is null for a visitor, who sees only the posts of public profiles.
        public static IQueryable<Post> VisibleTo(this IQueryable<Post> posts, ApplicationDbContext db,
            string? userId, bool isAdmin)
        {
            if (isAdmin)
            {
                return posts;
            }

            return posts.Where(p => !p.User!.IsPrivate
                || (userId != null && p.UserId == userId)
                || (userId != null && db.Follows.Any(f => f.FollowerId == userId
                                                       && f.FollowedId == p.UserId
                                                       && f.Status == FollowStatus.Accepted)));
        }
    }
}
