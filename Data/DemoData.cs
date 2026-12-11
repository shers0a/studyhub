using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Models;

namespace proiect_dotnet.Data
{
    public static class DemoData
    {
        public static async Task SeedAsync(IServiceProvider services)
        {    
            var db = services.GetRequiredService<ApplicationDbContext>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var configuration = services.GetRequiredService<IConfiguration>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DemoData");

            if( await db.StudyGroups.AnyAsync())
            {
                return;
            }

            // the demo users' password comes from User Secrets, not from the code
            var password = configuration["SeedUsers:Password"];
            if (string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("SeedUsers:Password is not configured. Demo data was not created.");
                return;
            }

            // users
            var maria = await CreateUserAsync(userManager, "maria.ionescu@studyhub.com", "Maria Ionescu",
                "Automatică și Calculatoare", "Anul 2, pasionată de baze de date.", password);
            var andrei = await CreateUserAsync(userManager, "andrei.popescu@studyhub.com", "Andrei Popescu",
                "Informatică", "Îmi plac algoritmii și problemele de concurs.", password);
            var ioana = await CreateUserAsync(userManager, "ioana.dumitrescu@studyhub.com", "Ioana Dumitrescu",
                "Informatică Economică", "Învăț C# și fac notițe pentru toată grupa.", password);

            if (maria == null || andrei == null || ioana == null)
            {
                logger.LogError("Demo users could not be created. Demo data was not created.");
                return;
            }

            // study groups, with members and messages
            var databases = new StudyGroup
            {
                Name = "Baze de date – pregătire examen",
                Description = "Recapitulăm SQL, normalizarea și tranzacțiile înainte de examen.",
                Subject = "Baze de date",
                CreatedAt = DateTime.UtcNow.AddDays(-10),
                Moderator = maria,
                Memberships =
                {
                    new GroupMembership { User = maria, Status = MembershipStatus.ACCEPTED },
                    new GroupMembership { User = andrei, Status = MembershipStatus.ACCEPTED },
                    new GroupMembership { User = ioana, Status = MembershipStatus.PENDING }
                },
                Messages =
                {
                    new GroupMessage { User = maria, Content = "Joi la 18:00 facem recapitulare la JOIN-uri. Cine vine?", CreatedAt = DateTime.UtcNow.AddDays(-3) },
                    new GroupMessage { User = andrei, Content = "Vin! Aduc și exercițiile din seminarul 5.", CreatedAt = DateTime.UtcNow.AddDays(-2) }
                }
            };

            var oop = new StudyGroup
            {
                Name = "POO în C#",
                Description = "Moștenire, interfețe și polimorfism, cu exemple în C#.",
                Subject = "Programare orientată pe obiecte",
                CreatedAt = DateTime.UtcNow.AddDays(-8),
                Moderator = ioana,
                Memberships =
                {
                    new GroupMembership { User = ioana, Status = MembershipStatus.ACCEPTED },
                    new GroupMembership { User = maria, Status = MembershipStatus.ACCEPTED }
                },
                Messages =
                {
                    new GroupMessage { User = ioana, Content = "Am urcat un rezumat despre interfețe vs. clase abstracte.", CreatedAt = DateTime.UtcNow.AddDays(-1) }
                }
            };

            var algorithms = new StudyGroup
            {
                Name = "Algoritmi și structuri de date",
                Description = "Rezolvăm împreună probleme de grafuri și programare dinamică.",
                Subject = "Algoritmi",
                CreatedAt = DateTime.UtcNow.AddDays(-6),
                Moderator = andrei,
                Memberships =
                {
                    new GroupMembership { User = andrei, Status = MembershipStatus.ACCEPTED },
                    new GroupMembership { User = ioana, Status = MembershipStatus.ACCEPTED },
                    new GroupMembership { User = maria, Status = MembershipStatus.PENDING }
                }
            };

            db.StudyGroups.AddRange(databases, oop, algorithms);

            // posts, with comments
            db.Posts.AddRange(
                new Post
                {
                    Title = "Rezumat: formele normale (1NF, 2NF, 3NF)",
                    Subject = "Baze de date",
                    TextContent = "1NF: valori atomice. 2NF: fără dependențe parțiale de cheie. 3NF: fără dependențe tranzitive. Exemplu complet în comentarii.",
                    CreatedAt = DateTime.UtcNow.AddDays(-5),
                    User = maria,
                    Comments =
                    {
                        new Comment { User = andrei, Content = "Foarte clar, mersi! Poți pune și un exemplu pentru BCNF?", CreatedAt = DateTime.UtcNow.AddDays(-4) }
                    }
                },
                new Post
                {
                    Title = "Exercițiu rezolvat: JOIN pe trei tabele",
                    Subject = "Baze de date",
                    TextContent = "Afișăm studenții, cursurile și notele: SELECT s.Nume, c.Titlu, n.Nota FROM Studenti s JOIN Note n ON n.StudentId = s.Id JOIN Cursuri c ON c.Id = n.CursId;",
                    CreatedAt = DateTime.UtcNow.AddDays(-4),
                    User = andrei
                },
                new Post
                {
                    Title = "Interfețe vs. clase abstracte",
                    Subject = "Programare orientată pe obiecte",
                    TextContent = "O clasă poate implementa mai multe interfețe, dar poate moșteni o singură clasă abstractă. Clasa abstractă poate avea și cod comun.",
                    CreatedAt = DateTime.UtcNow.AddDays(-3),
                    User = ioana,
                    Comments =
                    {
                        new Comment { User = maria, Content = "Bun rezumat! Din C# 8 interfețele pot avea și implementări implicite.", CreatedAt = DateTime.UtcNow.AddDays(-2) }
                    }
                },
                new Post
                {
                    Title = "Tutorial video: algoritmul lui Dijkstra",
                    Subject = "Algoritmi",
                    TextContent = "Un tutorial bun pentru drumuri minime în grafuri cu costuri pozitive.",
                    VideoUrl = "https://www.youtube.com/watch?v=GazC3A4OQTE", // Computerphile – Dijkstra's Algorithm
                    CreatedAt = DateTime.UtcNow.AddDays(-2),
                    User = andrei
                },
                new Post
                {
                    Title = "Programare dinamică: problema rucsacului",
                    Subject = "Algoritmi",
                    TextContent = "dp[i][w] = max(dp[i-1][w], dp[i-1][w - greutate[i]] + valoare[i]). Complexitate O(n * W).",
                    CreatedAt = DateTime.UtcNow.AddDays(-1),
                    User = ioana,
                    Comments =
                    {
                        new Comment { User = andrei, Content = "Merge și cu un singur vector, parcurs de la W în jos.", CreatedAt = DateTime.UtcNow.AddHours(-12) }
                    }
                }
            );

            // one single save: EF fills in the foreign keys (ModeratorId, GroupId, PostId, UserId) from the navigation properties
            await db.SaveChangesAsync();
        }

        // returns the existing user, or creates it with the User role; returns null if creation fails
        private static async Task<ApplicationUser?> CreateUserAsync(UserManager<ApplicationUser> userManager,
            string email, string displayName, string studyProgram, string bio, string password)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user != null)
            {
                return user;
            }

            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = displayName,
                StudyProgram = studyProgram,
                Bio = bio
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                return null;
            }

            await userManager.AddToRoleAsync(user, Roles.User);
            return user;
        }
    }
}