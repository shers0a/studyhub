namespace proiect_dotnet.Models
{
    // A user's reaction to a post (at most one per user per post).
    public class Reaction
    {
        public int Id {get; set;}

        public ReactionType Type {get; set;} = ReactionType.LIKE;
        public DateTime CreatedAt {get; set;} = DateTime.UtcNow;

        public int PostId {get; set;}
        public Post? Post {get; set;}

        public string UserId {get; set;} = string.Empty;
        public ApplicationUser? User {get; set;}
    }
}
