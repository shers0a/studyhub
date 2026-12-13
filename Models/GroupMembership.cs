namespace proiect_dotnet.Models
{
    public class GroupMembership
    {
        public int Id {get; set;} 

        public int GroupId {get; set;} 
        public StudyGroup? Group {get; set;}

        public string UserId {get; set;} = string.Empty;
        public ApplicationUser? User {get; set;}

        public MembershipStatus Status {get; set;} = MembershipStatus.PENDING;
        public DateTime RequestedAt {get; set;} = DateTime.UtcNow;
    }
}