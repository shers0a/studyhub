namespace proiect_dotnet.Models
{
  
    public class AdminUserViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsAdmin { get; set; }
        public int ViolationCount { get; set; }
        public int TimesBanned { get; set; }
        public DateTimeOffset? BannedUntil { get; set; }   // null = not banned right now
    }
}
