using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace proiect_dotnet.Services
{
    // Very simple automatic check: looks for the words listed in appsettings.json (Moderation:BlockedWords).
    // It ignores upper/lower case and diacritics (a, i, s, t with or without accents). It is NOT perfect:
    // the admin can still remove a post by hand (Admin/RemovePost).
    public class ContentFilter
    {
        private readonly Regex? _pattern;

        public ContentFilter(IConfiguration configuration)
        {
            var words = (configuration.GetSection("Moderation:BlockedWords").Get<string[]>() ?? Array.Empty<string>())
                .Where(w => !string.IsNullOrWhiteSpace(w))
                .Select(w => Regex.Escape(Normalize(w.Trim())))
                .ToArray();

            if (words.Length > 0)
            {
                _pattern = new Regex(
                    $@"(?<!\w)(?:{string.Join("|", words)})(?!\w)",
                    RegexOptions.CultureInvariant,
                    TimeSpan.FromSeconds(1));
            }
        }

        // True if any of the given texts contains a blocked word.
        public bool IsInappropriate(params string?[] texts)
        {
            if (_pattern == null) return false;
            return texts.Any(t => !string.IsNullOrWhiteSpace(t) && _pattern.IsMatch(Normalize(t)));
        }

        private static string Normalize(string text)
        {
            var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (var c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
