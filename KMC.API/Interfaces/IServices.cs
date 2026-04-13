using KMC.API.DTOs;
using KMC.API.Models;
namespace KMC.API.Interfaces
{
    /// <summary>
    /// Contract for event management operations (OOP: Interface abstraction)
    /// </summary>
    public interface IEventService
    {
        Task<IEnumerable<EventResponseDto>> GetAllEventsAsync();
        Task<EventResponseDto?> GetEventByIdAsync(int id);
        Task<IEnumerable<EventResponseDto>> SearchEventsAsync(EventSearchDto searchDto);
        Task<IEnumerable<EventResponseDto>> GetOrganizerEventsAsync(int organizerId);
        Task<EventResponseDto> CreateEventAsync(CreateEventDto dto, int organizerId);
        Task<EventResponseDto?> UpdateEventAsync(int id, UpdateEventDto dto, int organizerId);
        Task<bool> DeleteEventAsync(int id, int organizerId);
    }

    /// <summary>
    /// Contract for participant registration operations
    /// </summary>
    public interface IRegistrationService
    {
        Task<RegistrationResponseDto> RegisterAsync(CreateRegistrationDto dto, int userId);
        Task<IEnumerable<RegistrationResponseDto>> GetUserRegistrationsAsync(int userId);
        Task<IEnumerable<RegistrationResponseDto>> GetEventRegistrationsAsync(int eventId, int organizerId);
        Task<bool> CancelRegistrationAsync(int registrationId, int userId);
    }

    /// <summary>
    /// Contract for authentication operations
    /// </summary>
    public interface IAuthService
    {
        Task<AuthResponseDto?> LoginAsync(LoginDto dto);
        Task<AuthResponseDto> RegisterAsync(RegisterUserDto dto);
        Task<User?> GetUserByIdAsync(int id);
        Task<AuthResponseDto?> UpdateProfileAsync(int userId, UpdateProfileDto dto);
    }
}