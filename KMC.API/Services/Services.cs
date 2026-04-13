using KMC.API.Data;
using KMC.API.DTOs;
using KMC.API.Interfaces;
using KMC.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace KMC.API.Services
{
    public class EventService : IEventService
    {
        private readonly AppDbContext _context;
        public EventService(AppDbContext context) { _context = context; }

        public async Task<IEnumerable<EventResponseDto>> GetAllEventsAsync()
        {
            return await _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.Category)
                .Include(e => e.Registrations)
                .Where(e => e.IsPublished)
                .OrderBy(e => e.EventDate)
                .Select(e => MapToDto(e))
                .ToListAsync();
        }

        public async Task<EventResponseDto?> GetEventByIdAsync(int id)
        {
            var e = await _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.Category)
                .Include(e => e.Registrations)
                .FirstOrDefaultAsync(e => e.Id == id);
            return e == null ? null : MapToDto(e);
        }

        public async Task<IEnumerable<EventResponseDto>> SearchEventsAsync(EventSearchDto searchDto)
        {
            var query = _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.Category)
                .Include(e => e.Registrations)
                .Where(e => e.IsPublished)
                .AsQueryable();

            if (searchDto.FromDate.HasValue)
                query = query.Where(e => e.EventDate >= searchDto.FromDate.Value);

            if (searchDto.ToDate.HasValue)
                query = query.Where(e => e.EventDate <= searchDto.ToDate.Value);

            if (searchDto.CategoryId.HasValue)
                query = query.Where(e => e.CategoryId == searchDto.CategoryId.Value);

            if (!string.IsNullOrWhiteSpace(searchDto.Keyword))
                query = query.Where(e => e.Title.Contains(searchDto.Keyword) || e.Description.Contains(searchDto.Keyword));

            if (!string.IsNullOrWhiteSpace(searchDto.Location))
                query = query.Where(e => e.Location.Contains(searchDto.Location));

            return await query.OrderBy(e => e.EventDate).Select(e => MapToDto(e)).ToListAsync();
        }

        public async Task<IEnumerable<EventResponseDto>> GetOrganizerEventsAsync(int organizerId)
        {
            return await _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.Category)
                .Include(e => e.Registrations)
                .Where(e => e.OrganizerId == organizerId)
                .OrderByDescending(e => e.CreatedAt)
                .Select(e => MapToDto(e))
                .ToListAsync();
        }

        public async Task<EventResponseDto> CreateEventAsync(CreateEventDto dto, int organizerId)
        {
            var evt = new Event
            {
                Title = dto.Title,
                Description = dto.Description,
                EventDate = dto.EventDate,
                Location = dto.Location,
                CategoryId = dto.CategoryId,
                MaxParticipants = dto.MaxParticipants,
                IsPublished = dto.IsPublished,
                OrganizerId = organizerId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Events.Add(evt);
            await _context.SaveChangesAsync();

            await _context.Entry(evt).Reference(e => e.Organizer).LoadAsync();
            await _context.Entry(evt).Reference(e => e.Category).LoadAsync();
            return MapToDto(evt);
        }

        public async Task<EventResponseDto?> UpdateEventAsync(int id, UpdateEventDto dto, int organizerId)
        {
            var evt = await _context.Events
                .Include(e => e.Organizer)
                .Include(e => e.Category)
                .Include(e => e.Registrations)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (evt == null) return null;

            if (evt.OrganizerId != organizerId)
                throw new UnauthorizedAccessException("Only the event creator can update this event.");

            evt.Title = dto.Title;
            evt.Description = dto.Description;
            evt.EventDate = dto.EventDate;
            evt.Location = dto.Location;
            evt.CategoryId = dto.CategoryId;
            evt.MaxParticipants = dto.MaxParticipants;
            evt.IsPublished = dto.IsPublished;
            evt.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await _context.Entry(evt).Reference(e => e.Category).LoadAsync();
            return MapToDto(evt);
        }

        public async Task<bool> DeleteEventAsync(int id, int organizerId)
        {
            var evt = await _context.Events.FindAsync(id);
            if (evt == null) return false;

            if (evt.OrganizerId != organizerId)
                throw new UnauthorizedAccessException("Only the event creator can delete this event.");

            _context.Events.Remove(evt);
            await _context.SaveChangesAsync();
            return true;
        }

        private static EventResponseDto MapToDto(Event e)
        {
            var confirmed = e.Registrations?.Count(r => r.Status == RegistrationStatus.Confirmed) ?? 0;
            return new EventResponseDto
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                EventDate = e.EventDate,
                Location = e.Location,
                CategoryId = e.CategoryId,
                CategoryName = e.Category?.Name ?? "Unknown",
                MaxParticipants = e.MaxParticipants,
                CurrentRegistrations = confirmed,
                SpotsAvailable = e.MaxParticipants - confirmed,
                IsPublished = e.IsPublished,
                OrganizerName = e.Organizer?.FullName ?? "Unknown",
                OrganizerId = e.OrganizerId,
                CreatedAt = e.CreatedAt
            };
        }
    }

    public class RegistrationService : IRegistrationService
    {
        private readonly AppDbContext _context;
        public RegistrationService(AppDbContext context) { _context = context; }

        public async Task<RegistrationResponseDto> RegisterAsync(CreateRegistrationDto dto, int userId)
        {
            var evt = await _context.Events
                .Include(e => e.Registrations)
                .FirstOrDefaultAsync(e => e.Id == dto.EventId)
                ?? throw new KeyNotFoundException("Event not found.");

            if (!evt.IsPublished)
                throw new InvalidOperationException("Event is not available for registration.");

            var existingReg = await _context.Registrations
                .FirstOrDefaultAsync(r => r.EventId == dto.EventId && r.UserId == userId);

            if (existingReg != null)
            {
                if (existingReg.Status == RegistrationStatus.Cancelled)
                {
                    var reConfirmedCount = evt.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed);
                    existingReg.Status = reConfirmedCount >= evt.MaxParticipants
                        ? RegistrationStatus.WaitingList
                        : RegistrationStatus.Confirmed;
                    existingReg.RegisteredAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                    await _context.Entry(existingReg).Reference(r => r.Event).LoadAsync();
                    await _context.Entry(existingReg).Reference(r => r.User).LoadAsync();
                    return MapToDto(existingReg);
                }
                throw new InvalidOperationException("You are already registered for this event.");
            }

            if (evt.EventDate < DateTime.UtcNow)
                throw new InvalidOperationException("Cannot register for a past event.");

            var confirmedCount = evt.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed);
            var status = confirmedCount >= evt.MaxParticipants
                ? RegistrationStatus.WaitingList
                : RegistrationStatus.Confirmed;

            var registration = new Registration
            {
                EventId = dto.EventId,
                UserId = userId,
                Status = status,
                Notes = dto.Notes,
                RegisteredAt = DateTime.UtcNow
            };

            _context.Registrations.Add(registration);
            await _context.SaveChangesAsync();

            await _context.Entry(registration).Reference(r => r.Event).LoadAsync();
            await _context.Entry(registration).Reference(r => r.User).LoadAsync();

            return MapToDto(registration);
        }

        public async Task<IEnumerable<RegistrationResponseDto>> GetUserRegistrationsAsync(int userId)
        {
            return await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.User)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RegisteredAt)
                .Select(r => MapToDto(r))
                .ToListAsync();
        }

        public async Task<IEnumerable<RegistrationResponseDto>> GetEventRegistrationsAsync(int eventId, int organizerId)
        {
            var evt = await _context.Events.FindAsync(eventId)
                ?? throw new KeyNotFoundException("Event not found.");

            if (evt.OrganizerId != organizerId)
                throw new UnauthorizedAccessException("Access denied.");

            return await _context.Registrations
                .Include(r => r.Event)
                .Include(r => r.User)
                .Where(r => r.EventId == eventId)
                .OrderByDescending(r => r.RegisteredAt)
                .Select(r => MapToDto(r))
                .ToListAsync();
        }

        public async Task<bool> CancelRegistrationAsync(int registrationId, int userId)
        {
            var reg = await _context.Registrations
                .FirstOrDefaultAsync(r => r.Id == registrationId);
            if (reg == null) return false;
            if (reg.UserId != userId)
                throw new UnauthorizedAccessException("You can only cancel your own registrations.");

            reg.Status = RegistrationStatus.Cancelled;
            _context.Entry(reg).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return true;
        }

        private static RegistrationResponseDto MapToDto(Registration r)
        {
            return new RegistrationResponseDto
            {
                Id = r.Id,
                EventId = r.EventId,
                EventTitle = r.Event?.Title ?? "",
                EventDate = r.Event?.EventDate ?? DateTime.MinValue,
                Location = r.Event?.Location ?? "",
                ParticipantName = r.User?.FullName ?? "",
                UserName = r.User?.FullName ?? "",
                UserEmail = r.User?.Email ?? "",
                Status = r.Status.ToString(),
                RegisteredAt = r.RegisteredAt
            };
        }
    }

    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthService(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                return null;

            return new AuthResponseDto
            {
                Token = GenerateJwtToken(user),
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role.ToString(),
                UserId = user.Id
            };
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterUserDto dto)
        {
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                throw new InvalidOperationException("Email already registered.");

            var user = new User
            {
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = dto.Role,
                PhoneNumber = dto.PhoneNumber
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return new AuthResponseDto
            {
                Token = GenerateJwtToken(user),
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role.ToString(),
                UserId = user.Id
            };
        }

        public async Task<AuthResponseDto?> UpdateProfileAsync(int userId, UpdateProfileDto dto)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return null;
            user.FullName = dto.FullName;
            user.PhoneNumber = dto.PhoneNumber;
            await _context.SaveChangesAsync();
            return new AuthResponseDto
            {
                Token = GenerateJwtToken(user),
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role.ToString(),
                UserId = user.Id
            };
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            return await _context.Users.FindAsync(id);
        }

        private string GenerateJwtToken(User user)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["Jwt:Key"] ?? "KMC_SuperSecret_Key_2024_Secure!"));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"] ?? "KMC.API",
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}