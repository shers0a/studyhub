using System.ComponentModel.DataAnnotations;

namespace proiect_dotnet.Models
{
    public class StudyGroupFormViewModel
    {
        [Required(ErrorMessage = "The group name is required.")]
        [StringLength(100, ErrorMessage = "The name can have at most 100 characters")]
        public string Name {get; set;} = string.Empty;

        [Required(ErrorMessage = "The description is required.")]
        [StringLength(1000, ErrorMessage = "The description can have at most 1000 characters")]
        public string Description {get; set;} = string.Empty;
    
        [Required(ErrorMessage = "The subject is required.")]
        [StringLength(100, ErrorMessage = "The subject can have at most 100 characters.")]
        public string Subject{get; set;} = string.Empty;
    }
}