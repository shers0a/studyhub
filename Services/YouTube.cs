using System.Text.RegularExpressions;

namespace proiect_dotnet.Services
{
    // Turns a YouTube link into the address that can be shown in an <iframe>.
    // Accepted links:
    //   https://www.youtube.com/watch?v=ID      https://youtu.be/ID
    //   https://www.youtube.com/shorts/ID       https://www.youtube.com/embed/ID
    public static class YouTube
    {
        // a YouTube video id has exactly 11 characters: letters, digits, - and _
        private static readonly Regex IdPattern = new("^[A-Za-z0-9_-]{11}$");

        // returns the video id, or null if the link is not a YouTube video link
        public static string? GetVideoId(string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)) return null;
            if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) return null;

            var host = uri.Host.ToLowerInvariant();
            if (host.StartsWith("www.")) host = host[4..];
            if (host.StartsWith("m.")) host = host[2..];

            var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
            string? id = null;

            if (host == "youtu.be" && segments.Length >= 1)
            {
                id = segments[0];
            }
            else if (host == "youtube.com")
            {
                if (segments.Length == 1 && segments[0] == "watch")
                {
                    // the id is in the query string: ?v=ID&t=30s
                    id = uri.Query.TrimStart('?').Split('&')
                        .Select(part => part.Split('=', 2))
                        .Where(kv => kv.Length == 2 && kv[0] == "v")
                        .Select(kv => kv[1])
                        .FirstOrDefault();
                }
                else if (segments.Length >= 2 && (segments[0] == "shorts" || segments[0] == "embed"))
                {
                    id = segments[1];
                }
            }

            return id != null && IdPattern.IsMatch(id) ? id : null;
        }

        // the address for the <iframe>, or null if the link is not a YouTube video link
        public static string? EmbedUrl(string? url)
        {
            var id = GetVideoId(url);
            return id == null ? null : $"https://www.youtube-nocookie.com/embed/{id}";
        }
    }
}
