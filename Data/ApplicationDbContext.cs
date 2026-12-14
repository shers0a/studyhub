using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Models;

namespace proiect_dotnet.Data
{
    // The database context. IdentityDbContext<ApplicationUser> automatically creates
    // the Identity tables (AspNetUsers, AspNetRoles, etc.) using our own user class.
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DbSets for StudyGroup, Post, etc. will be added here.
        public DbSet<StudyGroup> StudyGroups {get; set;}
        public DbSet<GroupMembership> GroupMemberships {get; set;}
        public DbSet<GroupMessage> GroupMessages {get; set;}
        public DbSet<Post> Posts {get; set;}
        public DbSet<Comment> Comments {get; set;}
        public DbSet<Follow> Follows {get; set;}
        public DbSet<Reaction> Reactions {get; set;}
        public DbSet<Notification> Notifications {get; set;}
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); // required for Identity

            // All tables go in their own schema. Supabase exposes only the "public" schema through its
            // public REST API, so the user table (emails, password hashes) stays private.
            builder.HasDefaultSchema("studyhub");
            
            // notifications are deleted together with the user who receives them
            builder.Entity<Notification>()
                .HasOne(n => n.User).WithMany()
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // ...and together with the user who caused them
            builder.Entity<Notification>()
                .HasOne(n => n.Actor).WithMany()
                .HasForeignKey(n => n.ActorId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Notification>()
                .HasIndex(n => new {n.UserId, n.IsRead});

            builder.Entity<GroupMembership>()
                .HasIndex(m => new {m.GroupId, m.UserId})
                .IsUnique();

            //fks to AspNetUsers on restrict, otherwise multiple cascade paths which is a no no

            builder.Entity<StudyGroup>()
                .HasOne(g => g.Moderator).WithMany()
                .HasForeignKey(g => g.ModeratorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<GroupMembership>()
                .HasOne(m => m.User).WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<GroupMessage>()
                .HasOne(m => m.User).WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Post>()
                .HasOne(p => p.User).WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Comment>()
                .HasOne(c => c.User).WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // deleting a post deletes its comments
            builder.Entity<Comment>()
                .HasOne(c => c.Post).WithMany(p => p.Comments)
                .HasForeignKey(c => c.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            // a user can follow another user only once, and never themselves
            builder.Entity<Follow>()
                .HasKey(f => new {f.FollowerId, f.FollowedId});

            builder.Entity<Follow>()
                .ToTable(t => t.HasCheckConstraint("CK_Follows_NoSelfFollow", "\"FollowerId\" <> \"FollowedId\""));

            builder.Entity<Follow>()
                .HasOne(f => f.Follower).WithMany()
                .HasForeignKey(f => f.FollowerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Follow>()
                .HasOne(f => f.Followed).WithMany()
                .HasForeignKey(f => f.FollowedId)
                .OnDelete(DeleteBehavior.Restrict);

            // one reaction per user per post
            builder.Entity<Reaction>()
                .HasIndex(r => new {r.PostId, r.UserId})
                .IsUnique();

            builder.Entity<Reaction>()
                .HasOne(r => r.User).WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // deleting a post deletes its reactions
            builder.Entity<Reaction>()
                .HasOne(r => r.Post).WithMany(p => p.Reactions)
                .HasForeignKey(r => r.PostId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
