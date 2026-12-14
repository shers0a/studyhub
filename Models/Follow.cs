namespace proiect_dotnet.Models
{
    // Accepted must stay the first value (0): existing follows become Accepted.
    public enum FollowStatus { Accepted, Pending }

    // One row means: Follower follows Followed.
    public class Follow
    {
        public string FollowerId {get; set;} = string.Empty;
        public ApplicationUser? Follower {get; set;}

        public string FollowedId {get; set;} = string.Empty;
        public ApplicationUser? Followed {get; set;}

        // Accepted = the follower really follows. Pending = a request to a private profile, waiting for approval.
        public FollowStatus Status {get; set;} = FollowStatus.Accepted;

        public DateTime CreatedAt {get; set;} = DateTime.UtcNow;
    }
}
