namespace proiect_dotnet.Models
{
    // One row means: Follower follows Followed.
    public class Follow
    {
        public string FollowerId {get; set;} = string.Empty;
        public ApplicationUser? Follower {get; set;}

        public string FollowedId {get; set;} = string.Empty;
        public ApplicationUser? Followed {get; set;}

        public DateTime CreatedAt {get; set;} = DateTime.UtcNow;
    }
}
