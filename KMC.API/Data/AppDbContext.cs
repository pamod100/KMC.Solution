using KMC.API.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace KMC.API.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<Registration> Registrations { get; set; }
        public DbSet<Category> Categories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Event>()
                .HasOne(e => e.Organizer)
                .WithMany(u => u.OrganizedEvents)
                .HasForeignKey(e => e.OrganizerId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Event>()
                .HasOne(e => e.Category)
                .WithMany(c => c.Events)
                .HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Registration>()
                .HasOne(r => r.Event)
                .WithMany(e => e.Registrations)
                .HasForeignKey(r => r.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Registration>()
                .HasOne(r => r.User)
                .WithMany(u => u.Registrations)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Registration>()
                .HasIndex(r => new { r.EventId, r.UserId })
                .IsUnique();

            
            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Community", Description = "Community gatherings and social events", IconClass = "bi-people-fill", IsActive = true },
                new Category { Id = 2, Name = "Music", Description = "Concerts, performances and music events", IconClass = "bi-music-note-beamed", IsActive = true },
                new Category { Id = 3, Name = "Sports", Description = "Sports competitions and fitness events", IconClass = "bi-trophy-fill", IsActive = true },
                new Category { Id = 4, Name = "Education", Description = "Workshops, seminars and training events", IconClass = "bi-book-fill", IsActive = true },
                new Category { Id = 5, Name = "Culture", Description = "Cultural festivals and heritage events", IconClass = "bi-palette-fill", IsActive = true },
                new Category { Id = 6, Name = "Food", Description = "Food festivals and culinary events", IconClass = "bi-egg-fried", IsActive = true },
                new Category { Id = 7, Name = "Business", Description = "Business networking and trade events", IconClass = "bi-briefcase-fill", IsActive = true },
                new Category { Id = 8, Name = "Other", Description = "Other miscellaneous events", IconClass = "bi-star-fill", IsActive = true }
            );
        }
    }

    public static class DbSeeder
    {
        public static void Seed(AppDbContext context)
        {
          

            if (context.Users.Any()) return;

            var organizer1 = new User { FullName = "Chaminda Perera", Email = "organizer@kmc.lk", PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123"), Role = UserRole.Organizer };
            var organizer2 = new User { FullName = "Nimali Silva", Email = "nimali@events.lk", PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123"), Role = UserRole.Organizer };
            var publicUser = new User { FullName = "Kasun Fernando", Email = "kasun@gmail.com", PasswordHash = BCrypt.Net.BCrypt.HashPassword("password123"), Role = UserRole.Public };

            context.Users.AddRange(organizer1, organizer2, publicUser);
            context.SaveChanges();

            context.Events.AddRange(
                new Event { Title = "Kandy Esala Perahera", Description = "The grand annual pageant of Kandy.", EventDate = DateTime.UtcNow.AddDays(30), Location = "Kandy City Center", CategoryId = 5, MaxParticipants = 5000, OrganizerId = organizer1.Id },
                new Event { Title = "Kandy Literary Festival", Description = "Celebrating literature, poetry and arts.", EventDate = DateTime.UtcNow.AddDays(15), Location = "BMICH, Kandy", CategoryId = 4, MaxParticipants = 300, OrganizerId = organizer1.Id },
                new Event { Title = "Hill Capital Music Night", Description = "An evening of live music in the heart of Kandy.", EventDate = DateTime.UtcNow.AddDays(7), Location = "Kandy Lake Park", CategoryId = 2, MaxParticipants = 800, OrganizerId = organizer2.Id },
                new Event { Title = "Kandy Marathon 2025", Description = "Annual city marathon through scenic Kandy.", EventDate = DateTime.UtcNow.AddDays(45), Location = "Kandy City Routes", CategoryId = 3, MaxParticipants = 1000, OrganizerId = organizer2.Id },
                new Event { Title = "KMC Community Clean-Up Day", Description = "Keep our city clean and beautiful!", EventDate = DateTime.UtcNow.AddDays(5), Location = "Kandy City Parks & Streets", CategoryId = 1, MaxParticipants = 200, OrganizerId = organizer1.Id }
            );
            context.SaveChanges();
        }
    }
}