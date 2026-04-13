using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KMC.API.Models
{
    /// <summary>
    /// Represents a user of the platform (Organizer or Public User)
    /// </summary>
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; } = UserRole.Public;

        public string? PhoneNumber { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation property (OOP: Encapsulation of relationships)
        public ICollection<Event> OrganizedEvents { get; set; } = new List<Event>();
        public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
    }

    public enum UserRole { Public, Organizer, Admin }

    /// <summary>
    /// Represents a city event managed by an organizer
    /// </summary>
    public class Event
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public DateTime EventDate { get; set; }

        [Required, MaxLength(300)]
        public string Location { get; set; } = string.Empty;

        [Required]
        public int CategoryId { get; set; }

        [ForeignKey("CategoryId")]
        public Category? Category { get; set; }

        public int MaxParticipants { get; set; } = 100;
        public bool IsPublished { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        [Required]
        public int OrganizerId { get; set; }

        [ForeignKey("OrganizerId")]
        public User? Organizer { get; set; }

        public ICollection<Registration> Registrations { get; set; } = new List<Registration>();

        public int SpotsAvailable => MaxParticipants -
            Registrations.Count(r => r.Status == RegistrationStatus.Confirmed);
    }



    /// <summary>
    /// Represents a participant's registration for an event
    /// </summary>
    public class Registration
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EventId { get; set; }

        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        public RegistrationStatus Status { get; set; } = RegistrationStatus.Confirmed;

        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

        [MaxLength(500)]
        public string? Notes { get; set; }
    }

    public enum RegistrationStatus { Confirmed, Cancelled, WaitingList }
}
