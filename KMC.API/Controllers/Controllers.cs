using KMC.API.DTOs;
using KMC.API.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KMC.API.Controllers
{
    
    /// Authentication Controller - Register & Login
    
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        
        [HttpPost("register")]
        [ProducesResponseType(typeof(AuthResponseDto), 201)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> Register([FromBody] RegisterUserDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var result = await _authService.RegisterAsync(dto);
                return CreatedAtAction(nameof(Register), result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>Login and receive JWT token</summary>
        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponseDto), 200)]
        [ProducesResponseType(401)]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var result = await _authService.LoginAsync(dto);
            if (result == null) return Unauthorized(new { message = "Invalid credentials." });
            return Ok(result);
        }

        /// <summary>Update user profile</summary>
        [HttpPut("profile")]
        [Authorize]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var user = await _authService.UpdateProfileAsync(userId, dto);
            if (user == null) return NotFound();
            return Ok(user);
        }
    }

    /// <summary>
    /// Events Controller - Full CRUD with authorization
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class EventsController : ControllerBase
    {
        private readonly IEventService _eventService;

        public EventsController(IEventService eventService)
        {
            _eventService = eventService;
        }

        /// <summary>Get all published events</summary>
        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(IEnumerable<EventResponseDto>), 200)]
        public async Task<IActionResult> GetAll()
        {
            var events = await _eventService.GetAllEventsAsync();
            return Ok(events);
        }

        /// <summary>Get event by ID</summary>
        [HttpGet("{id:int}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(EventResponseDto), 200)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> GetById(int id)
        {
            var evt = await _eventService.GetEventByIdAsync(id);
            if (evt == null) return NotFound(new { message = "Event not found." });
            return Ok(evt);
        }

        /// <summary>Search events by date, category, keyword or location</summary>
        [HttpPost("search")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(IEnumerable<EventResponseDto>), 200)]
        public async Task<IActionResult> Search([FromBody] EventSearchDto searchDto)
        {
            var results = await _eventService.SearchEventsAsync(searchDto);
            return Ok(results);
        }

        /// <summary>Get all events for the authenticated organizer's dashboard</summary>
        [HttpGet("my-events")]
        [Authorize(Roles = "Organizer,Admin")]
        [ProducesResponseType(typeof(IEnumerable<EventResponseDto>), 200)]
        public async Task<IActionResult> GetMyEvents()
        {
            var organizerId = GetCurrentUserId();
            var events = await _eventService.GetOrganizerEventsAsync(organizerId);
            return Ok(events);
        }

        /// <summary>Create a new event (Organizer only)</summary>
        [HttpPost]
        [Authorize(Roles = "Organizer,Admin")]
        [ProducesResponseType(typeof(EventResponseDto), 201)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> Create([FromBody] CreateEventDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var organizerId = GetCurrentUserId();
            var evt = await _eventService.CreateEventAsync(dto, organizerId);
            return CreatedAtAction(nameof(GetById), new { id = evt.Id }, evt);
        }

        /// <summary>Update an event (Only the creator can update)</summary>
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Organizer,Admin")]
        [ProducesResponseType(typeof(EventResponseDto), 200)]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateEventDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var organizerId = GetCurrentUserId();
                var evt = await _eventService.UpdateEventAsync(id, dto, organizerId);
                if (evt == null) return NotFound(new { message = "Event not found." });
                return Ok(evt);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        /// <summary>Delete an event (Only the creator can delete)</summary>
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Organizer,Admin")]
        [ProducesResponseType(204)]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var organizerId = GetCurrentUserId();
                var result = await _eventService.DeleteEventAsync(id, organizerId);
                if (!result) return NotFound(new { message = "Event not found." });
                return NoContent();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        private int GetCurrentUserId() =>
            int.Parse(User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier)!);
    }

    /// <summary>
    /// Registrations Controller - Participant registration management
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RegistrationsController : ControllerBase
    {
        private readonly IRegistrationService _registrationService;

        public RegistrationsController(IRegistrationService registrationService)
        {
            _registrationService = registrationService;
        }

        /// <summary>Register current user for an event</summary>
        [HttpPost]
        [ProducesResponseType(typeof(RegistrationResponseDto), 201)]
        [ProducesResponseType(400)]
        public async Task<IActionResult> Register([FromBody] CreateRegistrationDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var userId = GetCurrentUserId();
                var result = await _registrationService.RegisterAsync(dto, userId);
                return CreatedAtAction(nameof(GetMyRegistrations), result);
            }
            catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        /// <summary>Get all registrations for the current user</summary>
        [HttpGet("my-registrations")]
        [ProducesResponseType(typeof(IEnumerable<RegistrationResponseDto>), 200)]
        public async Task<IActionResult> GetMyRegistrations()
        {
            var userId = GetCurrentUserId();
            var registrations = await _registrationService.GetUserRegistrationsAsync(userId);
            return Ok(registrations);
        }

        /// <summary>Get registrations for a specific event (Organizer only)</summary>
        [HttpGet("event/{eventId:int}")]
        [Authorize(Roles = "Organizer,Admin")]
        [ProducesResponseType(typeof(IEnumerable<RegistrationResponseDto>), 200)]
        public async Task<IActionResult> GetEventRegistrations(int eventId)
        {
            try
            {
                var organizerId = GetCurrentUserId();
                var registrations = await _registrationService.GetEventRegistrationsAsync(eventId, organizerId);
                return Ok(registrations);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        /// <summary>Cancel a registration</summary>
        [HttpPatch("{id:int}/cancel")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> Cancel(int id)
        {
            try
            {
                var userId = GetCurrentUserId();
                var result = await _registrationService.CancelRegistrationAsync(id, userId);
                if (!result) return NotFound(new { message = "Registration not found." });
                return Ok(new { success = true, message = "Registration cancelled successfully." });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        private int GetCurrentUserId() =>
            int.Parse(User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier)!);
    }
}