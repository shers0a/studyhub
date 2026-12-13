using System.ComponentModel.DataAnnotations;

namespace proiect_dotnet.Models
{
    // What the user fills in when creating a post.
    public class PostFormViewModel
    {
        [Required(ErrorMessage = "The title is required.")]
        [StringLength(200, ErrorMessage = "The title can have at most 200 characters.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "The subject is required.")]
        [StringLength(100, ErrorMessage = "The subject can have at most 100 characters.")]
        public string Subject { get; set; } = string.Empty;

        [Display(Name = "Text")]
        [StringLength(10000, ErrorMessage = "The text can have at most 10000 characters.")]
        public string? TextContent { get; set; }

        [Display(Name = "Image")]
        public IFormFile? Image { get; set; }
    }
}
