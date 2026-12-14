namespace proiect_dotnet.Models
{
    // A notification shown to one user (the bell in the navbar).
    public class Notification
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;   // who receives it
        public ApplicationUser? User { get; set; }

        public string Message { get; set; } = string.Empty;
        public string? Url { get; set; }                     // where it leads when clicked
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
