namespace proiect_dotnet.Models
{
    public enum ReactionType {LIKE, LOVE, HELPFUL}

    // How each reaction is shown on the site.
    public static class ReactionTypeExtensions
    {
        public static string Emoji(this ReactionType type) => type switch
        {
            ReactionType.LIKE => "👍",
            ReactionType.LOVE => "❤️",
            ReactionType.HELPFUL => "💡",
            _ => "👍"
        };

        public static string Label(this ReactionType type) => type switch
        {
            ReactionType.LIKE => "Like",
            ReactionType.LOVE => "Love",
            ReactionType.HELPFUL => "Helpful",
            _ => "Like"
        };
    }
}
