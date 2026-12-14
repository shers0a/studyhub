using proiect_dotnet.Models;

namespace proiect_dotnet.Services
{
    public static class NotificationExtensions
    {
        // The name shown in notification texts.
        public static string ShownName(this ApplicationUser? user) =>
            string.IsNullOrWhiteSpace(user?.DisplayName) ? (user?.UserName ?? "Someone") : user!.DisplayName;
    }
}
