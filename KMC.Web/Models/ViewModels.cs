using System.ComponentModel.DataAnnotations;
namespace KMC.Web.Models
{
    public class EventViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public string Location { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public int MaxParticipants { get; set; }
        public int CurrentRegistrations { get; set; }
        public bool IsPublished { get; set; }
        public string OrganizerName { get; set; } = string.Empty;
        public int OrganizerId { get; set; }
        public DateTime CreatedAt { get; set; }
        public int SpotsAvailable => MaxParticipants - CurrentRegistrations;
    }

    public class LoginViewModel
    {
        [Required, EmailAddress] public string Email { get; set; } = string.Empty;
        [Required] public string Password { get; set; } = string.Empty;
    }

    public class RegisterViewModel
    {
        [Required] public string FullName { get; set; } = string.Empty;
        [Required, EmailAddress] public string Email { get; set; } = string.Empty;
        [Required, MinLength(6)] public string Password { get; set; } = string.Empty;
        public bool IsOrganizer { get; set; }
    }

    public class AuthResponseViewModel
    {
        public string Token { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int UserId { get; set; }
    }

    public class CreateEventViewModel
    {
        [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
        [MaxLength(2000)] public string Description { get; set; } = string.Empty;
        [Required] public DateTime EventDate { get; set; } = DateTime.Now.AddDays(7);
        [Required, MaxLength(300)] public string Location { get; set; } = string.Empty;
        [Required] public int CategoryId { get; set; }
        [Range(1, 100000)] public int MaxParticipants { get; set; } = 100;
    }

    public class RegistrationViewModel
    {
        public int Id { get; set; }
        public int EventId { get; set; }
        public string EventTitle { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public string Location { get; set; } = string.Empty;
        public string ParticipantName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime RegisteredAt { get; set; }
    }
}