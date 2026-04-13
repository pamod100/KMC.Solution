using FluentAssertions;
using KMC.API.Data;
using KMC.API.DTOs;
using KMC.API.Models;
using KMC.API.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace KMC.Tests
{
    // =====================================================================
    // TEST HELPERS - Factory for creating in-memory database contexts
    // =====================================================================
    public static class TestDbFactory
    {
        public static AppDbContext CreateContext(string dbName = "")
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: string.IsNullOrEmpty(dbName) ? Guid.NewGuid().ToString() : dbName)
                .Options;
            return new AppDbContext(options);
        }

        public static User CreateOrganizer(int id = 1) => new User
        {
            Id = id,
            FullName = "Test Organizer",
            Email = $"organizer{id}@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("password"),
            Role = UserRole.Organizer
        };

        public static User CreatePublicUser(int id = 2) => new User
        {
            Id = id,
            FullName = "Test User",
            Email = $"user{id}@test.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("password"),
            Role = UserRole.Public
        };

        public static Event CreateEvent(int id, int organizerId, DateTime? date = null) => new Event
        {
            Id = id,
            Title = $"Test Event {id}",
            Description = "Test Description",
            EventDate = date ?? DateTime.UtcNow.AddDays(10),
            Location = "Kandy",
            CategoryId = 5, // 5 = Culture
            MaxParticipants = 50,
            OrganizerId = organizerId,
            IsPublished = true
        };
    }

    // =====================================================================
    // UNIT TESTS: EventService
    // =====================================================================
    public class EventServiceTests
    {
        [Fact]
        public async Task GetAllEvents_ShouldReturnOnlyPublishedEvents()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext();
            var organizer = TestDbFactory.CreateOrganizer();
            context.Users.Add(organizer);
            context.Events.AddRange(
                TestDbFactory.CreateEvent(1, organizer.Id),
                new Event
                {
                    Id = 2,
                    Title = "Draft Event",
                    Description = "Draft",
                    EventDate = DateTime.UtcNow.AddDays(5),
                    Location = "Kandy",
                    CategoryId = 3,
                    MaxParticipants = 20, // 3 = Sports
                    OrganizerId = organizer.Id,
                    IsPublished = false
                }
            );
            await context.SaveChangesAsync();
            var service = new EventService(context);

            // Act
            var events = await service.GetAllEventsAsync();

            // Assert
            events.Should().HaveCount(1);
            events.First().Title.Should().Be("Test Event 1");
        }

        [Fact]
        public async Task CreateEvent_ShouldPersistAndReturnNewEvent()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext();
            var organizer = TestDbFactory.CreateOrganizer();
            context.Users.Add(organizer);
            await context.SaveChangesAsync();
            var service = new EventService(context);
            var dto = new CreateEventDto
            {
                Title = "New Kandy Festival",
                Description = "Annual festival",
                EventDate = DateTime.UtcNow.AddDays(30),
                Location = "Kandy Lake",
                CategoryId = 5,
                MaxParticipants = 200 // 5 = Culture
            };

            // Act
            var result = await service.CreateEventAsync(dto, organizer.Id);

            // Assert
            result.Should().NotBeNull();
            result.Title.Should().Be("New Kandy Festival");
            result.OrganizerId.Should().Be(organizer.Id);
            result.MaxParticipants.Should().Be(200);
            context.Events.Should().HaveCount(1);
        }

        [Fact]
        public async Task UpdateEvent_ByCorrectOrganizer_ShouldSucceed()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext();
            var organizer = TestDbFactory.CreateOrganizer();
            context.Users.Add(organizer);
            context.Events.Add(TestDbFactory.CreateEvent(1, organizer.Id));
            await context.SaveChangesAsync();
            var service = new EventService(context);
            var updateDto = new UpdateEventDto
            {
                Title = "Updated Title",
                Description = "Updated Desc",
                EventDate = DateTime.UtcNow.AddDays(20),
                Location = "New Location",
                CategoryId = 2, // 2 = Music
                MaxParticipants = 150,
                IsPublished = true
            };

            // Act
            var result = await service.UpdateEventAsync(1, updateDto, organizer.Id);

            // Assert
            result.Should().NotBeNull();
            result!.Title.Should().Be("Updated Title");
            result.Location.Should().Be("New Location");
        }

        [Fact]
        public async Task UpdateEvent_ByWrongOrganizer_ShouldThrowUnauthorized()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext();
            var organizer1 = TestDbFactory.CreateOrganizer(1);
            var organizer2 = TestDbFactory.CreateOrganizer(2);
            context.Users.AddRange(organizer1, organizer2);
            context.Events.Add(TestDbFactory.CreateEvent(1, organizer1.Id));
            await context.SaveChangesAsync();
            var service = new EventService(context);
            var updateDto = new UpdateEventDto { Title = "Hack", Description = "", EventDate = DateTime.UtcNow.AddDays(1), Location = "X", CategoryId = 8, MaxParticipants = 10 }; // 8 = Other

            // Act & Assert - Should throw UnauthorizedAccessException
            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => service.UpdateEventAsync(1, updateDto, organizer2.Id)
            );
        }

        [Fact]
        public async Task DeleteEvent_ByCorrectOrganizer_ShouldReturnTrue()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext();
            var organizer = TestDbFactory.CreateOrganizer();
            context.Users.Add(organizer);
            context.Events.Add(TestDbFactory.CreateEvent(1, organizer.Id));
            await context.SaveChangesAsync();
            var service = new EventService(context);

            // Act
            var result = await service.DeleteEventAsync(1, organizer.Id);

            // Assert
            result.Should().BeTrue();
            context.Events.Should().BeEmpty();
        }

        [Fact]
        public async Task SearchEvents_ByCategory_ShouldReturnMatchingEvents()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext();
            var organizer = TestDbFactory.CreateOrganizer();
            context.Users.Add(organizer);
            context.Events.AddRange(
                new Event { Id = 1, Title = "Cultural Fest", Description = "Fest", EventDate = DateTime.UtcNow.AddDays(10), Location = "Kandy", CategoryId = 5, MaxParticipants = 100, OrganizerId = organizer.Id, IsPublished = true }, // 5 = Culture
                new Event { Id = 2, Title = "Sports Day", Description = "Sports", EventDate = DateTime.UtcNow.AddDays(5), Location = "Kandy", CategoryId = 3, MaxParticipants = 100, OrganizerId = organizer.Id, IsPublished = true } // 3 = Sports
            );
            await context.SaveChangesAsync();
            var service = new EventService(context);

            // Act
            var results = await service.SearchEventsAsync(new EventSearchDto { CategoryId = 5 });

            // Assert
            results.Should().HaveCount(1);
            results.First().Title.Should().Be("Cultural Fest");
        }

        [Fact]
        public async Task SearchEvents_ByKeyword_ShouldMatchTitleAndDescription()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext();
            var organizer = TestDbFactory.CreateOrganizer();
            context.Users.Add(organizer);
            context.Events.Add(new Event { Id = 1, Title = "Esala Perahera", Description = "Grand procession in Kandy", EventDate = DateTime.UtcNow.AddDays(10), Location = "Kandy", CategoryId = 5, MaxParticipants = 1000, OrganizerId = organizer.Id, IsPublished = true });
            await context.SaveChangesAsync();
            var service = new EventService(context);

            // Act
            var results = await service.SearchEventsAsync(new EventSearchDto { Keyword = "Perahera" });

            // Assert
            results.Should().HaveCount(1);
        }
    }

    // =====================================================================
    // UNIT TESTS: RegistrationService
    // =====================================================================
    public class RegistrationServiceTests
    {
        [Fact]
        public async Task Register_ValidUserAndEvent_ShouldSucceed()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext();
            var organizer = TestDbFactory.CreateOrganizer(1);
            var user = TestDbFactory.CreatePublicUser(2);
            context.Users.AddRange(organizer, user);
            context.Events.Add(TestDbFactory.CreateEvent(1, organizer.Id));
            await context.SaveChangesAsync();
            var service = new RegistrationService(context);

            // Act
            var result = await service.RegisterAsync(new CreateRegistrationDto { EventId = 1 }, user.Id);

            // Assert
            result.Should().NotBeNull();
            result.Status.Should().Be("Confirmed");
            result.EventId.Should().Be(1);
        }

        [Fact]
        public async Task Register_DuplicateRegistration_ShouldThrowInvalidOperation()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext();
            var organizer = TestDbFactory.CreateOrganizer(1);
            var user = TestDbFactory.CreatePublicUser(2);
            context.Users.AddRange(organizer, user);
            context.Events.Add(TestDbFactory.CreateEvent(1, organizer.Id));
            context.Registrations.Add(new Registration { EventId = 1, UserId = user.Id, Status = RegistrationStatus.Confirmed });
            await context.SaveChangesAsync();
            var service = new RegistrationService(context);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.RegisterAsync(new CreateRegistrationDto { EventId = 1 }, user.Id)
            );
        }

        [Fact]
        public async Task Register_WhenEventFull_ShouldSetWaitingListStatus()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext();
            var organizer = TestDbFactory.CreateOrganizer(1);
            var user1 = TestDbFactory.CreatePublicUser(2);
            var user2 = TestDbFactory.CreatePublicUser(3);
            user2.Email = "user3@test.com";
            context.Users.AddRange(organizer, user1, user2);
            var evt = new Event { Id = 1, Title = "Full Event", Description = "Full", EventDate = DateTime.UtcNow.AddDays(5), Location = "Kandy", CategoryId = 5, MaxParticipants = 1, OrganizerId = organizer.Id, IsPublished = true };
            context.Events.Add(evt);
            context.Registrations.Add(new Registration { EventId = 1, UserId = user1.Id, Status = RegistrationStatus.Confirmed });
            await context.SaveChangesAsync();
            var service = new RegistrationService(context);

            // Act
            var result = await service.RegisterAsync(new CreateRegistrationDto { EventId = 1 }, user2.Id);

            // Assert
            result.Status.Should().Be("WaitingList");
        }

        [Fact]
        public async Task CancelRegistration_ShouldUpdateStatusToCancelled()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext();
            var organizer = TestDbFactory.CreateOrganizer(1);
            var user = TestDbFactory.CreatePublicUser(2);
            context.Users.AddRange(organizer, user);
            context.Events.Add(TestDbFactory.CreateEvent(1, organizer.Id));
            context.Registrations.Add(new Registration { Id = 1, EventId = 1, UserId = user.Id, Status = RegistrationStatus.Confirmed });
            await context.SaveChangesAsync();
            var service = new RegistrationService(context);

            // Act
            var result = await service.CancelRegistrationAsync(1, user.Id);

            // Assert
            result.Should().BeTrue();
            var reg = context.Registrations.First();
            reg.Status.Should().Be(RegistrationStatus.Cancelled);
        }

        [Fact]
        public async Task GetUserRegistrations_ShouldReturnOnlyUserRegistrations()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext();
            var organizer = TestDbFactory.CreateOrganizer(1);
            var user1 = TestDbFactory.CreatePublicUser(2);
            var user2 = TestDbFactory.CreatePublicUser(3); user2.Email = "u3@t.com";
            context.Users.AddRange(organizer, user1, user2);
            context.Events.Add(TestDbFactory.CreateEvent(1, organizer.Id));
            context.Registrations.AddRange(
                new Registration { Id = 1, EventId = 1, UserId = user1.Id, Status = RegistrationStatus.Confirmed },
                new Registration { Id = 2, EventId = 1, UserId = user2.Id, Status = RegistrationStatus.Confirmed }
            );
            await context.SaveChangesAsync();
            var service = new RegistrationService(context);

            // Act
            var regs = await service.GetUserRegistrationsAsync(user1.Id);

            // Assert
            regs.Should().HaveCount(1);
        }
    }

    // =====================================================================
    // INTEGRATION TESTS: Full workflow tests
    // =====================================================================
    public class EventWorkflowIntegrationTests
    {
        [Fact]
        public async Task FullEventLifecycle_CreateSearchRegister_ShouldWorkEndToEnd()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext("integration_lifecycle");
            var organizer = TestDbFactory.CreateOrganizer(1);
            var user = TestDbFactory.CreatePublicUser(2);
            context.Users.AddRange(organizer, user);
            await context.SaveChangesAsync();

            var eventService = new EventService(context);
            var registrationService = new RegistrationService(context);

            // Act 1: Create event
            var created = await eventService.CreateEventAsync(new CreateEventDto
            {
                Title = "Kandy Night Market",
                Description = "Street food and crafts",
                EventDate = DateTime.UtcNow.AddDays(14),
                Location = "Kandy City Center",
                CategoryId = 1,
                MaxParticipants = 100 // 1 = Community
            }, organizer.Id);

            // Act 2: Search for the event
            var searchResults = await eventService.SearchEventsAsync(new EventSearchDto { Keyword = "Market" });

            // Act 3: Register for the event
            var registration = await registrationService.RegisterAsync(
                new CreateRegistrationDto { EventId = created.Id }, user.Id);

            // Act 4: Check updated registration count
            var eventDetail = await eventService.GetEventByIdAsync(created.Id);

            // Assert all steps worked
            created.Title.Should().Be("Kandy Night Market");
            searchResults.Should().HaveCount(1);
            registration.Status.Should().Be("Confirmed");
            eventDetail!.CurrentRegistrations.Should().Be(1);
        }

        [Fact]
        public async Task OrganizerCannotUpdateAnotherOrganizersEvent()
        {
            // Arrange
            using var context = TestDbFactory.CreateContext("integration_auth");
            var org1 = TestDbFactory.CreateOrganizer(1);
            var org2 = TestDbFactory.CreateOrganizer(2); org2.Email = "org2@test.com";
            context.Users.AddRange(org1, org2);
            context.Events.Add(TestDbFactory.CreateEvent(1, org1.Id));
            await context.SaveChangesAsync();

            var service = new EventService(context);
            var dto = new UpdateEventDto { Title = "Hijacked", Description = "", EventDate = DateTime.UtcNow.AddDays(1), Location = "X", CategoryId = 8, MaxParticipants = 10 }; // 8 = Other

            // Act & Assert - Security rule enforced at service layer
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateEventAsync(1, dto, org2.Id));
        }
    }
}