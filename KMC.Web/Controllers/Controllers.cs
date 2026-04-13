using KMC.Web.Models;
using KMC.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace KMC.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IApiService _api;
        public HomeController(IApiService api) { _api = api; }

        public async Task<IActionResult> Index()
        {
            var events = await _api.GetAsync<List<EventViewModel>>("api/events") ?? new();
            return View(events.Take(6).ToList());
        }

        public IActionResult Error() => View();
        public IActionResult FAQ() => View();
        public IActionResult OrganizerGuide() => View();
        public IActionResult EventGuidelines() => View();
    }

    public class AccountController : Controller
    {
        private readonly IApiService _api;
        public AccountController(IApiService api) { _api = api; }

        [HttpGet] public IActionResult Login() => View();
        [HttpGet] public IActionResult Register() => View();

        [HttpPost]
        public async Task<IActionResult> LoginAjax([FromBody] LoginAjaxDto dto)
        {
            var result = await _api.PostAsync<AuthResponseViewModel>("api/auth/login", new
            {
                Email = dto.Email,
                Password = dto.Password
            });
            if (result == null)
                return Json(new { success = false, message = "Invalid email or password." });
            HttpContext.Session.SetString("Token", result.Token);
            HttpContext.Session.SetString("UserName", result.FullName);
            HttpContext.Session.SetString("UserRole", result.Role);
            HttpContext.Session.SetString("UserId", result.UserId.ToString());
            string redirect = result.Role == "Organizer" ? "/Organizer/Dashboard" : "/Events";
            return Json(new { success = true, redirectUrl = redirect });
        }

        [HttpPost]
        public async Task<IActionResult> RegisterAjax([FromBody] RegisterAjaxDto dto)
        {
            var result = await _api.PostAsync<AuthResponseViewModel>("api/auth/register", new
            {
                FullName = dto.FullName,
                Email = dto.Email,
                Password = dto.Password,
                Role = dto.Role,
                PhoneNumber = dto.PhoneNumber
            });
            if (result == null)
                return Json(new { success = false, message = "Registration failed. Email may already be in use." });
            HttpContext.Session.SetString("Token", result.Token);
            HttpContext.Session.SetString("UserName", result.FullName);
            HttpContext.Session.SetString("UserRole", result.Role);
            HttpContext.Session.SetString("UserId", result.UserId.ToString());
            string redirect = result.Role == "Organizer" ? "/Organizer/Dashboard" : "/Events";
            return Json(new { success = true, redirectUrl = redirect });
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var token = HttpContext.Session.GetString("Token");
            if (string.IsNullOrEmpty(token)) return RedirectToAction("Login");
            return View();
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
        {
            var token = HttpContext.Session.GetString("Token");
            if (string.IsNullOrEmpty(token))
                return Json(new { success = false, message = "Session expired." });

            var result = await _api.PutAsync<AuthResponseViewModel>("api/auth/profile", new
            {
                FullName = dto.FullName,
                PhoneNumber = dto.PhoneNumber
            }, token);

            if (result == null)
                return Json(new { success = false, message = "Failed to update profile." });

            HttpContext.Session.SetString("UserName", dto.FullName);
            return Json(new { success = true, message = "Profile updated successfully!" });
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }

    public class EventsController : Controller
    {
        private readonly IApiService _api;
        public EventsController(IApiService api) { _api = api; }

        public async Task<IActionResult> Index(string? keyword, string? category, string? fromDate, string? toDate)
        {
            List<EventViewModel>? events;
            if (!string.IsNullOrEmpty(keyword) || !string.IsNullOrEmpty(category) || !string.IsNullOrEmpty(fromDate))
            {
                var searchDto = new
                {
                    Keyword = keyword,
                    CategoryId = string.IsNullOrEmpty(category) ? (int?)null : int.Parse(category),
                    FromDate = string.IsNullOrEmpty(fromDate) ? (DateTime?)null : DateTime.Parse(fromDate),
                    ToDate = string.IsNullOrEmpty(toDate) ? (DateTime?)null : DateTime.Parse(toDate)
                };
                events = await _api.PostAsync<List<EventViewModel>>("api/events/search", searchDto) ?? new();
            }
            else
            {
                events = await _api.GetAsync<List<EventViewModel>>("api/events") ?? new();
            }
            ViewBag.Keyword = keyword;
            ViewBag.Category = category;
            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;
            return View(events);
        }

        public async Task<IActionResult> Details(int id)
        {
            var evt = await _api.GetAsync<EventViewModel>($"api/events/{id}");
            if (evt == null) return NotFound();
            return View(evt);
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> RegisterAjax([FromBody] EventRegisterDto dto)
        {
            var token = HttpContext.Session.GetString("Token");
            if (string.IsNullOrEmpty(token))
                return Json(new { success = false, message = "Please login first.", redirectToLogin = true });
            var result = await _api.PostAsync<object>("api/registrations", new { EventId = dto.EventId }, token);
            if (result == null)
                return Json(new { success = false, message = "Registration failed. You may already be registered." });
            return Json(new { success = true });
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> CancelRegistration(int id)
        {
            var token = HttpContext.Session.GetString("Token");
            if (string.IsNullOrEmpty(token))
                return Json(new { success = false, message = "Session expired." });
            var result = await _api.PatchAsync<object>($"api/registrations/{id}/cancel", token);
            if (result == null)
                return Json(new { success = false, message = "Failed to cancel registration." });
            return Json(new { success = true });
        }
    }

    public class OrganizerController : Controller
    {
        private readonly IApiService _api;
        public OrganizerController(IApiService api) { _api = api; }

        private string? GetToken() => HttpContext.Session.GetString("Token");
        private bool IsOrganizer() => HttpContext.Session.GetString("UserRole") == "Organizer";

        public async Task<IActionResult> Dashboard()
        {
            if (!IsOrganizer()) return RedirectToAction("Login", "Account");
            var events = await _api.GetAsync<List<EventViewModel>>("api/events/my-events", GetToken()) ?? new();
            return View(events);
        }

        [HttpGet]
        public IActionResult CreateEvent()
        {
            if (!IsOrganizer()) return RedirectToAction("Login", "Account");
            return View();
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> CreateEventAjax([FromBody] CreateEventAjaxDto dto)
        {
            var token = GetToken();
            if (string.IsNullOrEmpty(token))
                return Json(new { success = false, message = "Session expired. Please login again." });

            var result = await _api.PostAsync<EventViewModel>("api/events", new
            {
                Title = dto.Title,
                Description = dto.Description ?? "",
                EventDate = dto.EventDate,
                Location = dto.Location,
                CategoryId = dto.CategoryId,
                MaxParticipants = dto.MaxParticipants == 0 ? 100 : dto.MaxParticipants
            }, token);

            if (result == null)
                return Json(new { success = false, message = "Failed to create event. Please try again." });

            return Json(new { success = true });
        }

        [HttpGet]
        public async Task<IActionResult> EditEvent(int id)
        {
            if (!IsOrganizer()) return RedirectToAction("Login", "Account");
            var evt = await _api.GetAsync<EventViewModel>($"api/events/{id}");
            if (evt == null) return NotFound();
            var model = new CreateEventViewModel
            {
                Title = evt.Title,
                Description = evt.Description,
                EventDate = evt.EventDate,
                Location = evt.Location,
                CategoryId = evt.CategoryId,
                MaxParticipants = evt.MaxParticipants
            };
            ViewBag.EventId = id;
            return View("EditEvent", model);
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> EditEventAjax([FromBody] EditEventAjaxDto dto)
        {
            var token = GetToken();
            if (string.IsNullOrEmpty(token))
                return Json(new { success = false, message = "Session expired. Please login again." });

            var result = await _api.PutAsync<EventViewModel>($"api/events/{dto.Id}", new
            {
                Title = dto.Title,
                Description = dto.Description ?? "",
                EventDate = dto.EventDate,
                Location = dto.Location,
                CategoryId = dto.CategoryId,
                MaxParticipants = dto.MaxParticipants == 0 ? 100 : dto.MaxParticipants,
                IsPublished = true
            }, token);

            if (result == null)
                return Json(new { success = false, message = "Failed to update event." });

            return Json(new { success = true });
        }

        [HttpPost("Organizer/DeleteEvent/{id}")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            if (!IsOrganizer()) return RedirectToAction("Login", "Account");
            var success = await _api.DeleteAsync($"api/events/{id}", GetToken());
            if (success)
                TempData["Success"] = "Event deleted successfully.";
            return RedirectToAction("Dashboard");
        }

        public async Task<IActionResult> EventRegistrations(int id)
        {
            if (!IsOrganizer()) return RedirectToAction("Login", "Account");
            var registrations = await _api.GetAsync<List<RegistrationViewModel>>($"api/registrations/event/{id}", GetToken()) ?? new();
            ViewBag.EventId = id;
            return View(registrations);
        }

        public async Task<IActionResult> MyRegistrations()
        {
            var token = GetToken();
            if (string.IsNullOrEmpty(token)) return RedirectToAction("Login", "Account");
            var registrations = await _api.GetAsync<List<RegistrationViewModel>>("api/registrations/my-registrations", token) ?? new();
            return View(registrations);
        }
    }

    public class RegisterAjaxDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public int Role { get; set; }
        public string? PhoneNumber { get; set; }
    }

    public class LoginAjaxDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class EventRegisterDto
    {
        public int EventId { get; set; }
    }

    public class CreateEventAjaxDto
    {
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime EventDate { get; set; }
        public string Location { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public int MaxParticipants { get; set; }
    }

    public class EditEventAjaxDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime EventDate { get; set; }
        public string Location { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public int MaxParticipants { get; set; }
    }

    public class UpdateProfileDto
    {
        public string FullName { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
    }
}