using System.ComponentModel.DataAnnotations;

namespace proiect_dotnet.Models
{
    // Data shown and edited on the profile edit form.
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 50 characters.")]
        [Display(Name = "Full name")]
        public string DisplayName { get; set; } = string.Empty;

        [Required(ErrorMessage = "A short description is required.")]
        [StringLength(500, ErrorMessage = "The description cannot exceed 500 characters.")]
        [Display(Name = "Short description")]
        public string? Bio { get; set; }

        [Required(ErrorMessage = "Faculty is required.")]
        [StringLength(100, ErrorMessage = "Faculty cannot exceed 100 characters.")]
        [Display(Name = "Faculty")]
        public string? StudyProgram { get; set; }

        [Required(ErrorMessage = "Year of study is required.")]
        [Range(1, 6, ErrorMessage = "Year of study must be a number between 1 and 6.")]
        [Display(Name = "Year of study")]
        public int? StudyYear { get; set; }

        // false = public, true = private
        [Display(Name = "Profile visibility")]
        public bool IsPrivate { get; set; }

        // The newly uploaded picture (optional).
        [Display(Name = "Profile picture")]
        public IFormFile? AvatarFile { get; set; }

        // The picture currently saved, only used to display it in the form.
        public string? CurrentAvatarUrl { get; set; }
    }
}
