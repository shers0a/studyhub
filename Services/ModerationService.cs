using Microsoft.AspNetCore.Identity;
using proiect_dotnet.Data;
using proiect_dotnet.Models;

namespace proiect_dotnet.Services
{
    public enum ModerationOutcome
    {
        Warning,         // strike recorded, nothing else happens yet
        Banned,          // reached the limit: temporary ban
        AccountDeleted,  // was already banned once and did it again: account deleted
        Exempt           // administrators receive no strikes
    }

    public record ModerationResult(
        ModerationOutcome Outcome,
        int Strikes,
        DateTimeOffset? BannedUntil,
        string UserMessage,    // text to show to the author of the post
        string AdminMessage);  // text to show to an admin who removed the post

    // The rules:
    //   * every inappropriate post is taken down and counts as one strike;
    //   * at 3 strikes the account is banned for a number of days (Moderation:BanDays, default 7);
    //   * after that ban, the NEXT inappropriate post deletes the account completely.
    public class ModerationService
    {
        public const int MaxViolations = 3;

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AccountDeletionService _deletion;
        private readonly int _banDays;

        public ModerationService(
            UserManager<ApplicationUser> userManager,
            AccountDeletionService deletion,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _deletion = deletion;
            _banDays = Math.Max(1, configuration.GetValue("Moderation:BanDays", 7));
        }

        // Call this AFTER the inappropriate post was removed (or refused).
        // If the result is Banned or AccountDeleted and the author is the logged-in user, sign him out.
        public async Task<ModerationResult> RegisterViolationAsync(ApplicationUser user)
        {
            var name = string.IsNullOrWhiteSpace(user.DisplayName) ? (user.Email ?? "The user") : user.DisplayName;

            if (await _userManager.IsInRoleAsync(user, Roles.Admin))
            {
                return new ModerationResult(ModerationOutcome.Exempt, 0, null,
                    "The post was removed.",
                    "Post removed (administrators receive no strikes).");
            }

            // Already banned once before -> the account is deleted for good.
            if (user.TimesBanned >= 1)
            {
                var result = await _deletion.DeleteAccountAsync(user);
                if (!result.Succeeded)
                    throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));

                return new ModerationResult(ModerationOutcome.AccountDeleted, MaxViolations, null,
                    "Your post was removed. Because you had already been banned before, your account has been deleted.",
                    $"Post removed. {name} had already been banned once, so the account was deleted.");
            }

            user.ViolationCount++;

            if (user.ViolationCount >= MaxViolations)
            {
                var until = DateTimeOffset.UtcNow.AddDays(_banDays);
                user.ViolationCount = 0;
                user.TimesBanned++;
                user.LockoutEnabled = true;
                user.LockoutEnd = until;
                await _userManager.UpdateAsync(user);
                await _userManager.UpdateSecurityStampAsync(user);   // invalidates the current login

                return new ModerationResult(ModerationOutcome.Banned, MaxViolations, until,
                    $"Your post was removed. You reached {MaxViolations} violations, so your account is banned for {_banDays} days. " +
                    "After the ban, one more violation will delete your account.",
                    $"Post removed. {name} reached {MaxViolations} violations and is banned until {until:dd MMM yyyy HH:mm} UTC.");
            }

            await _userManager.UpdateAsync(user);

            return new ModerationResult(ModerationOutcome.Warning, user.ViolationCount, null,
                $"Your post was removed because it breaks the community rules. Warning {user.ViolationCount} of {MaxViolations}: " +
                $"at {MaxViolations} your account is banned for {_banDays} days.",
                $"Post removed. {name} now has {user.ViolationCount} of {MaxViolations} violations.");
        }
    }
}
