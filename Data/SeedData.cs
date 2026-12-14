using Microsoft.AspNetCore.Identity;
using proiect_dotnet.Models;

namespace proiect_dotnet.Data
{
    // Runs at application startup: creates the roles and the admin account if they do not exist.
    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var configuration = services.GetRequiredService<IConfiguration>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");

            // 1. Create the roles (only if missing, so this is safe to run on every startup).
            foreach (var roleName in new[] { Roles.Admin, Roles.User })
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            // 1b. Create the standard test user (optional). Email and password come from User Secrets:
            //     SeedUser:Email and SeedUser:Password. Nothing is stored in the code or in Git.
            var userEmail = configuration["SeedUser:Email"];
            var userPassword = configuration["SeedUser:Password"];

            if (!string.IsNullOrWhiteSpace(userEmail) && !string.IsNullOrWhiteSpace(userPassword)
                && await userManager.FindByEmailAsync(userEmail) == null)
            {
                var testUser = new ApplicationUser
                {
                    UserName = userEmail,
                    Email = userEmail,
                    EmailConfirmed = true,
                    DisplayName = "Test User",
                    CreatedAt = DateTime.UtcNow
                };

                var created = await userManager.CreateAsync(testUser, userPassword);
                if (created.Succeeded)
                {
                    await userManager.AddToRoleAsync(testUser, Roles.User);
                }
                else
                {
                    logger.LogError("Could not create the test user: {Errors}",
                        string.Join("; ", created.Errors.Select(e => e.Description)));
                }
            }

            // 2. Create the admin account. The password is NOT stored in the code or in Git:
            //    it comes from User Secrets (SeedAdmin:Password).
            var adminEmail = configuration["SeedAdmin:Email"];
            var adminPassword = configuration["SeedAdmin:Password"];

            if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            {
                logger.LogWarning("SeedAdmin:Email / SeedAdmin:Password are not configured. Admin account was not created.");
                return;
            }

            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    DisplayName = "Administrator",
                    CreatedAt = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(admin, adminPassword);
                if (!result.Succeeded)
                {
                    logger.LogError("Could not create the admin account: {Errors}",
                        string.Join("; ", result.Errors.Select(e => e.Description)));
                    return;
                }
            }

            if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
            {
                await userManager.AddToRoleAsync(admin, Roles.Admin);
            }

            // 3. Accounts created before roles existed (e.g. test accounts) get the User role.
            foreach (var user in userManager.Users.ToList())
            {
                if (user.Id != admin.Id && (await userManager.GetRolesAsync(user)).Count == 0)
                {
                    await userManager.AddToRoleAsync(user, Roles.User);
                }
            }
        }
    }
}
