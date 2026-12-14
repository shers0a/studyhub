using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Models;
using proiect_dotnet.Services;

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

            // the demo users' password comes from User Secrets, not from the code
            // (falls back to SeedUser:Password, the standard test user's password)
            var password = configuration["SeedUsers:Password"] ?? configuration["SeedUser:Password"];
            if (string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("SeedUsers:Password is not configured. Demo data was not created.");
                return;
            }

            // The team's accounts: created if they are missing, also when the demo data below already exists.
            await CreateUserAsync(userManager, "laura@test.com", "Laura Popovici",
                "Informatică", "Studentă la Calculatoare, lucrez la StudyHub.", password, 2, logger);
            await CreateUserAsync(userManager, "ion@test.com", "Ion Marin",
                "Informatică", "Mă pregătesc pentru examenul de structuri de date.", password, 2, logger);
            await CreateUserAsync(userManager, "maria@test.com", "Maria Dobre",
                "Informatică", "Îmi place să explic matematica colegilor.", password, 1, logger);
            await CreateUserAsync(userManager, "gigel@test.com", "Gigel Popescu",
                "Informatică", "Programare web și baze de date.", password, 2, logger);

            // The demo groups and posts are created only when SeedUsers:DemoContent is true in User Secrets
            // (off by default, until the materials and study groups features are finished).
            if (!configuration.GetValue("SeedUsers:DemoContent", false))
            {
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
                Description = "Recapitulăm SQL, modelarea datelor și tranzacțiile înainte de examen.",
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

            // only the groups that don't exist yet (by name), so the demo also works on a database that already has groups
            foreach (var group in new[] { databases, oop, algorithms })
            {
                if (!await db.StudyGroups.AnyAsync(g => g.Name == group.Name))
                {
                    db.StudyGroups.Add(group);
                }
            }

            // posts, with comments
            var demoPosts = new List<Post>
            {
                new Post
                {
                    Title = "Rezumat: modelarea datelor (entități, atribute, relații)",
                    Subject = "Baze de date",
                    TextContent = "Entitate = obiect din problemă (devine tabelă); atribut = proprietate a entității. Relații: 1:1, 1:N și N:M (rezolvată cu o tabelă de legătură). Cheia primară identifică rândul, cheia străină face legătura între tabele. Exemplu în schema din postarea următoare.",
                    CreatedAt = DateTime.UtcNow.AddDays(-5),
                    User = maria,
                    Comments =
                    {
                        new Comment { User = andrei, Content = "Foarte clar, mersi! Poți pune și un exemplu cu o relație N:M?", CreatedAt = DateTime.UtcNow.AddDays(-4) }
                    }
                },
                new Post
                {
                    Title = "Schemă: diagrama entitate-relație (Student – Înscriere – Curs)",
                    Subject = "Baze de date",
                    TextContent = "Un student se poate înscrie la mai multe cursuri, iar un curs are mai mulți studenți: relația se rezolvă prin tabela Înscriere.",
                    ImagePath = "/demo/modelare-date.png", // the picture is in wwwroot/demo (committed in Git, unlike wwwroot/uploads)
                    CreatedAt = DateTime.UtcNow.AddDays(-4).AddHours(-3),
                    User = maria,
                    Comments =
                    {
                        new Comment { User = ioana, Content = "Schema ajută mult, mulțumesc!", CreatedAt = DateTime.UtcNow.AddDays(-3).AddHours(-20) }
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
            };

            // only the posts that don't exist yet (by title)
            foreach (var post in demoPosts)
            {
                if (!await db.Posts.AnyAsync(p => p.Title == post.Title))
                {
                    db.Posts.Add(post);
                }
            }

            // one single save: EF fills in the foreign keys (ModeratorId, GroupId, PostId, UserId) from the navigation properties
            await db.SaveChangesAsync();
        }

        // Demo follows and reactions, so the feed and the reaction counts have content for the presentation.
        // Runs at every startup but only adds what is missing, so it also works on a database that was
        // seeded before this step existed. Posts are found by their (seeded) title.
        public static async Task SeedFollowsAndReactionsAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();

            var users = await db.Users
                .Where(u => u.Email == "maria.ionescu@studyhub.com"
                         || u.Email == "andrei.popescu@studyhub.com"
                         || u.Email == "ioana.dumitrescu@studyhub.com")
                .ToDictionaryAsync(u => u.Email!, u => u.Id);

            if (users.Count < 3)
            {
                return; // the demo users don't exist (SeedUsers:Password not configured)
            }

            var maria = users["maria.ionescu@studyhub.com"];
            var andrei = users["andrei.popescu@studyhub.com"];
            var ioana = users["ioana.dumitrescu@studyhub.com"];

            // who follows whom (all accepted)
            var follows = new[]
            {
                (Follower: maria, Followed: andrei),
                (Follower: maria, Followed: ioana),
                (Follower: andrei, Followed: maria),
                (Follower: ioana, Followed: andrei)
            };

            foreach (var (follower, followed) in follows)
            {
                if (!await db.Follows.AnyAsync(f => f.FollowerId == follower && f.FollowedId == followed))
                {
                    db.Follows.Add(new Follow
                    {
                        FollowerId = follower,
                        FollowedId = followed,
                        Status = FollowStatus.Accepted,
                        CreatedAt = DateTime.UtcNow.AddDays(-7)
                    });
                }
            }

            // reactions on the seeded posts, mostly "Util" (HELPFUL)
            var reactions = new[]
            {
                (Post: "Rezumat: modelarea datelor (entități, atribute, relații)", User: andrei, Type: ReactionType.HELPFUL),
                (Post: "Rezumat: modelarea datelor (entități, atribute, relații)", User: ioana, Type: ReactionType.HELPFUL),
                (Post: "Schemă: diagrama entitate-relație (Student – Înscriere – Curs)", User: andrei, Type: ReactionType.LOVE),
                (Post: "Schemă: diagrama entitate-relație (Student – Înscriere – Curs)", User: ioana, Type: ReactionType.HELPFUL),
                (Post: "Exercițiu rezolvat: JOIN pe trei tabele", User: maria, Type: ReactionType.LIKE),
                (Post: "Interfețe vs. clase abstracte", User: maria, Type: ReactionType.HELPFUL),
                (Post: "Interfețe vs. clase abstracte", User: andrei, Type: ReactionType.LOVE),
                (Post: "Tutorial video: algoritmul lui Dijkstra", User: maria, Type: ReactionType.HELPFUL),
                (Post: "Tutorial video: algoritmul lui Dijkstra", User: ioana, Type: ReactionType.HELPFUL),
                (Post: "Programare dinamică: problema rucsacului", User: andrei, Type: ReactionType.HELPFUL)
            };

            var titles = reactions.Select(r => r.Post).Distinct().ToList();
            var postIds = await db.Posts
                .Where(p => titles.Contains(p.Title))
                .GroupBy(p => p.Title)
                .Select(g => new { Title = g.Key, Id = g.Min(p => p.Id) })   // the first post with that title
                .ToDictionaryAsync(p => p.Title, p => p.Id);

            foreach (var (title, userId, type) in reactions)
            {
                if (!postIds.TryGetValue(title, out var postId))
                {
                    continue; // the post was deleted
                }

                // at most one reaction per user per post (unique index)
                if (!await db.Reactions.AnyAsync(r => r.PostId == postId && r.UserId == userId))
                {
                    db.Reactions.Add(new Reaction { PostId = postId, UserId = userId, Type = type });
                }
            }

            await db.SaveChangesAsync();
        }

        // Extra demo content that shows the rest of the features: a private profile with a pending and an
        // accepted follow request, notifications, a user close to a ban (admin page), more posts and reactions.
        // Only runs with SeedUsers:DemoContent = true, and only once (it stops if its marker post exists).
        public static async Task SeedExtrasAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var configuration = services.GetRequiredService<IConfiguration>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DemoData");

            if (!configuration.GetValue("SeedUsers:DemoContent", false))
            {
                return;
            }

            var password = configuration["SeedUsers:Password"] ?? configuration["SeedUser:Password"];
            if (string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            var maria = await userManager.FindByEmailAsync("maria.ionescu@studyhub.com");
            var andrei = await userManager.FindByEmailAsync("andrei.popescu@studyhub.com");
            var ioana = await userManager.FindByEmailAsync("ioana.dumitrescu@studyhub.com");
            var laura = await userManager.FindByEmailAsync("laura@test.com");
            if (maria == null || andrei == null || ioana == null || laura == null)
            {
                return; // the base demo users don't exist
            }

            var elena = await CreateUserAsync(userManager, "elena.radu@studyhub.com", "Elena Radu",
                "Automatică și Calculatoare", "Profil privat: postările mele se văd doar celor care mă urmăresc.",
                password, 3, logger, isPrivate: true);
            var bogdan = await CreateUserAsync(userManager, "bogdan.munteanu@studyhub.com", "Bogdan Munteanu",
                "Informatică", "Cont folosit pentru a demonstra moderarea.", password, 1, logger);
            if (elena == null || bogdan == null)
            {
                return;
            }

            const string lauraPostTitle = "Cum organizăm un proiect ASP.NET Core MVC";
            if (await db.Posts.AnyAsync(p => p.Title == lauraPostTitle))
            {
                return; // already added
            }

            // the user is one violation away from a temporary ban (see Admin > Users)
            bogdan.ViolationCount = 2;
            await userManager.UpdateAsync(bogdan);

            // follows: a pending request to the private profile, an accepted one, and a few public follows
            void AddFollow(ApplicationUser follower, ApplicationUser followed, FollowStatus status) =>
                db.Follows.Add(new Follow { FollowerId = follower.Id, FollowedId = followed.Id, Status = status, CreatedAt = DateTime.UtcNow.AddDays(-2) });

            if (!await db.Follows.AnyAsync(f => f.FollowerId == andrei.Id && f.FollowedId == elena.Id)) AddFollow(andrei, elena, FollowStatus.Pending);
            if (!await db.Follows.AnyAsync(f => f.FollowerId == ioana.Id && f.FollowedId == elena.Id)) AddFollow(ioana, elena, FollowStatus.Accepted);
            if (!await db.Follows.AnyAsync(f => f.FollowerId == laura.Id && f.FollowedId == maria.Id)) AddFollow(laura, maria, FollowStatus.Accepted);
            if (!await db.Follows.AnyAsync(f => f.FollowerId == laura.Id && f.FollowedId == andrei.Id)) AddFollow(laura, andrei, FollowStatus.Accepted);
            if (!await db.Follows.AnyAsync(f => f.FollowerId == andrei.Id && f.FollowedId == laura.Id)) AddFollow(andrei, laura, FollowStatus.Accepted);

            // posts: one by a test account, one by the private profile (visible only to its followers)
            var lauraPost = new Post
            {
                Title = lauraPostTitle,
                Subject = "Dezvoltarea aplicațiilor web",
                TextContent = "Structura pe care o folosim: Models (entități), Data (DbContext și migrări), Controllers, Views și Services pentru logica reutilizabilă. Migrările se aplică la pornire cu MigrateAsync().",
                CreatedAt = DateTime.UtcNow.AddHours(-20),
                User = laura,
                Comments =
                {
                    new Comment { User = andrei, Content = "Foarte util! Cum ați împărțit rolurile între utilizator și admin?", CreatedAt = DateTime.UtcNow.AddHours(-18) },
                    new Comment { User = ioana, Content = "Eu aș adăuga și un serviciu separat pentru validarea conținutului.", CreatedAt = DateTime.UtcNow.AddHours(-15) }
                }
            };
            var elenaPost = new Post
            {
                Title = "Notițe pentru colocviul de algoritmi",
                Subject = "Algoritmi",
                TextContent = "Parcurgerea în lățime folosește o coadă (O(V + E)), iar cea în adâncime o stivă sau recursivitate. Pentru drumuri minime cu costuri pozitive folosim Dijkstra.",
                CreatedAt = DateTime.UtcNow.AddHours(-30),
                User = elena
            };
            db.Posts.AddRange(lauraPost, elenaPost);
            await db.SaveChangesAsync();

            // reactions (the three kinds)
            db.Reactions.AddRange(
                new Reaction { PostId = lauraPost.Id, UserId = andrei.Id, Type = ReactionType.HELPFUL },
                new Reaction { PostId = lauraPost.Id, UserId = ioana.Id, Type = ReactionType.LOVE },
                new Reaction { PostId = lauraPost.Id, UserId = maria.Id, Type = ReactionType.LIKE },
                new Reaction { PostId = elenaPost.Id, UserId = ioana.Id, Type = ReactionType.HELPFUL });

            // notifications (unread), so the bell has content for the presentation
            void Notify(ApplicationUser to, ApplicationUser from, string message, string url, int hoursAgo) =>
                db.Notifications.Add(new Notification
                {
                    UserId = to.Id, ActorId = from.Id, Message = message, Url = url,
                    CreatedAt = DateTime.UtcNow.AddHours(-hoursAgo)
                });

            Notify(elena, andrei, $"{andrei.ShownName()} wants to follow you.", "/Profiles/Requests", 3);
            Notify(ioana, elena, $"{elena.ShownName()} accepted your follow request.", $"/Profiles/Details/{elena.Id}", 24);
            Notify(laura, andrei, $"{andrei.ShownName()} started following you.", $"/Profiles/Details/{andrei.Id}", 40);
            Notify(laura, andrei, $"{andrei.ShownName()} reacted {ReactionType.HELPFUL.Emoji()} to your post “{lauraPost.Title}”.", $"/Posts/Details/{lauraPost.Id}", 19);
            Notify(laura, ioana, $"{ioana.ShownName()} reacted {ReactionType.LOVE.Emoji()} to your post “{lauraPost.Title}”.", $"/Posts/Details/{lauraPost.Id}", 17);
            Notify(laura, andrei, $"{andrei.ShownName()} commented on your post “{lauraPost.Title}”.", $"/Posts/Details/{lauraPost.Id}", 18);

            var dbGroup = await db.StudyGroups.FirstOrDefaultAsync(g => g.Name == "Baze de date – pregătire examen");
            if (dbGroup != null)
            {
                Notify(maria, ioana, $"{ioana.ShownName()} wants to join your group “{dbGroup.Name}”.", $"/StudyGroups/Details/{dbGroup.Id}", 6);
            }

            await db.SaveChangesAsync();
        }

        // returns the existing user, or creates it with the User role; returns null if creation fails
        private static async Task<ApplicationUser?> CreateUserAsync(UserManager<ApplicationUser> userManager,
            string email, string displayName, string studyProgram, string bio, string password, int? studyYear = null, ILogger? logger = null, bool isPrivate = false)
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
                StudyYear = studyYear,
                IsPrivate = isPrivate,
                Bio = bio
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                // e.g. the password does not meet the Identity rules (digit, upper and lower case letter, symbol)
                logger?.LogError("Could not create {Email}: {Errors}", email,
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                return null;
            }

            await userManager.AddToRoleAsync(user, Roles.User);
            return user;
        }
    }
}