using KMC.API.Models;
using System.ComponentModel.DataAnnotations;

namespace KMC.API.DTOs
{
    // ===================== AUTH DTOs =====================
    public class RegisterUserDto
    {
        [Required] public string FullName { get; set; } = string.Empty;
        [Required, EmailAddress] public string Email { get; set; } = string.Empty;
        [Required, MinLength(6)] public string Password { get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.Public;
        public string? PhoneNumber { get; set; }
    }

    public class LoginDto
    {
        [Required, EmailAddress] public string Email { get; set; } = string.Empty;
        [Required] public string Password { get; set; } = string.Empty;
    }

    public class AuthResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int UserId { get; set; }
    }

    // ===================== CATEGORY DTOs =====================
    public class CategoryResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? IconClass { get; set; }
        public bool IsActive { get; set; }
    }

    // ===================== EVENT DTOs =====================
    public class CreateEventDto
    {
        [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
        [MaxLength(2000)] public string Description { get; set; } = string.Empty;
        [Required] public DateTime EventDate { get; set; }
        [Required, MaxLength(300)] public string Location { get; set; } = string.Empty;
        [Required] public int CategoryId { get; set; }
        public int MaxParticipants { get; set; } = 100;
        public bool IsPublished { get; set; } = true;
    }

    public class UpdateEventDto
    {
        [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
        [MaxLength(2000)] public string Description { get; set; } = string.Empty;
        [Required] public DateTime EventDate { get; set; }
        [Required, MaxLength(300)] public string Location { get; set; } = string.Empty;
        [Required] public int CategoryId { get; set; }
        public int MaxParticipants { get; set; } = 100;
        public bool IsPublished { get; set; } = true;
    }

    public class EventResponseDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public string Location { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int MaxParticipants { get; set; }
        public int CurrentRegistrations { get; set; }
        public int SpotsAvailable { get; set; }
        public bool IsPublished { get; set; }
        public string OrganizerName { get; set; } = string.Empty;
        public int OrganizerId { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class EventSearchDto
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int? CategoryId { get; set; }
        public string? Keyword { get; set; }
        public string? Location { get; set; }
    }

    // ===================== REGISTRATION DTOs =====================
    public class CreateRegistrationDto
    {
        [Required] public int EventId { get; set; }
        [MaxLength(500)] public string? Notes { get; set; }
    }

    public class RegistrationResponseDto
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


    public class UpdateProfileDto
    {
        public string FullName { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
    }
}