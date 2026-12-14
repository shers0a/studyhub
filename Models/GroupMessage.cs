using System.ComponentModel.DataAnnotations;

namespace proiect_dotnet.Models
{
    public class GroupMessage
    {
        public int Id {get; set;}

        [Required, StringLength(2000)]
        public string Content {get; set;} = string.Empty;

        public DateTime CreatedAt {get; set;} = DateTime.UtcNow;

        public int GroupId {get; set;}
        public StudyGroup? Group {get; set;}
        
        // null = the author deleted his account (or was removed); the message stays in the chat.
        public string? UserId {get; set;}
        public ApplicationUser? User {get; set;}

        public const string DeletedAuthorText = "This account has been deleted";

        // Not stored in the database (no setter). Load the message with .Include(m => m.User) first.
        public bool AuthorDeleted => UserId == null;
        public string AuthorName => UserId == null
            ? DeletedAuthorText
            : (string.IsNullOrWhiteSpace(User?.DisplayName) ? (User?.UserName ?? string.Empty) : User!.DisplayName);
    }
}