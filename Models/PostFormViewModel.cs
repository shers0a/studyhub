using System.ComponentModel.DataAnnotations;

namespace proiect_dotnet.Models
{
    // What the user fills in when creating or editing a post.
    public class PostFormViewModel
    {
        // 0 when creating a new post, the post's id when editing
        public int Id { get; set; }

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

        // only used when editing: the image the post already has, and whether to remove it
        public string? CurrentImagePath { get; set; }

        [Display(Name = "Remove the current image")]
        public bool RemoveImage { get; set; }
    }
}
