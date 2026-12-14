using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace proiect_dotnet.Models
{
    // The application user: extends IdentityUser (Id, UserName, Email, PasswordHash, etc.)
    // and adds the StudyHub profile fields.
    public class ApplicationUser : IdentityUser
    {
        [Required(ErrorMessage = "Display name is required.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Display name must be between 2 and 50 characters.")]
        [Display(Name = "Display name")]
        public string DisplayName { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Bio cannot exceed 500 characters.")]
        [Display(Name = "Bio")]
        public string? Bio { get; set; }

        [StringLength(200)]
        [Display(Name = "Profile picture (URL)")]
        public string? AvatarUrl { get; set; }

        [StringLength(100)]
        [Display(Name = "Faculty / Study program")]
        public string? StudyProgram { get; set; }

        // Year of study (1-6). Filled in on the profile form.
        [Range(1, 6)]
        [Display(Name = "Year of study")]
        public int? StudyYear { get; set; }

        // false = public profile (default): everybody sees all of it.
        // true  = private profile: others see only the name, the description and the picture.
        public bool IsPrivate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Moderation. Inappropriate posts since the last ban (reaching the limit = temporary ban).
        public int ViolationCount { get; set; }

        // How many times this account was already banned. After a ban, the next violation deletes the account.
        public int TimesBanned { get; set; }
    }
}
