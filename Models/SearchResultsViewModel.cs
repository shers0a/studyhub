namespace proiect_dotnet.Models
{
    // Results of the global search: students, study materials (posts) and study groups.
    public class SearchResultsViewModel
    {
        public string? Search { get; set; }
        public List<ApplicationUser> Students { get; set; } = new();
        public List<Post> Materials { get; set; } = new();
        public List<StudyGroup> Groups { get; set; } = new();

        public bool HasResults => Students.Count > 0 || Materials.Count > 0 || Groups.Count > 0;
    }
}
