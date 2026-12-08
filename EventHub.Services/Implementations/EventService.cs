
using Microsoft.EntityFrameworkCore;

using EventHub.Data;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Event;
using EventHub.Data.Models;
using EventHub.Web.ViewModels.Category;
using System.ComponentModel.DataAnnotations;
using EventHub.Web.ViewModels.Venue;
using System.Data;

namespace EventHub.Services.Implementations
{
    public partial class EventService : IEventService
    {
        private readonly ApplicationDbContext dbContext;

        public EventService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<bool> ExistsAsync(int eventId)
        {
            return await dbContext.Events
                .AnyAsync(e => e.Id == eventId);
        }

        public async Task<bool> IsOrganizerAsync(
            int eventId,
            string userId)
        {
            return await dbContext.Events
                .AnyAsync(e =>
                    e.Id == eventId &&
                    e.OrganizerId == userId);
        }

        public async Task<EventQueryViewModel> GetAllAsync(
            EventQueryViewModel query,
            string? userId = null)
        {
            DateTime now = DateTime.UtcNow;

            IQueryable<Event> eventsQuery = dbContext.Events
                .AsNoTracking()
                .Where(e =>
                    e.IsApproved &&
                    !e.IsCancelled &&
                    e.StartDate > now);

            if (!string.IsNullOrWhiteSpace(query.SearchTerm))
            {
                string searchTerm = query.SearchTerm.Trim();

                eventsQuery = eventsQuery.Where(e =>
                    e.Title.Contains(searchTerm) ||
                    e.Description.Contains(searchTerm) ||
                    e.Category.Name.Contains(searchTerm) ||
                    e.Venue.Name.Contains(searchTerm) ||
                    e.Venue.City.Contains(searchTerm));
            }

            if (query.CategoryId.HasValue)
            {
                eventsQuery = eventsQuery.Where(e =>
                    e.CategoryId == query.CategoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.City))
            {
                string city = query.City.Trim();

                eventsQuery = eventsQuery.Where(e =>
                    e.Venue.City == city);
            }

            query.TotalEvents = await eventsQuery.CountAsync();

            query.CurrentPage = Math.Clamp(
                query.CurrentPage,
                1,
                Math.Max(1, query.TotalPages));

            eventsQuery = query.Sorting switch
            {
                EventSorting.Newest => eventsQuery
                    .OrderByDescending(e => e.CreatedOn)
                    .ThenBy(e => e.Id),

                EventSorting.HighestRated => eventsQuery
                    .OrderByDescending(e => dbContext.Reviews
                        .Where(r => r.EventId == e.Id)
                        .Average(r => (double?)r.Rating) ?? 0)
                    .ThenBy(e => e.Id),

                EventSorting.MostPopular => eventsQuery
                    .OrderByDescending(e => dbContext.Reservations
                        .Count(r =>
                            r.EventId == e.Id &&
                            !r.IsCancelled))
                    .ThenBy(e => e.Id),

                EventSorting.TitleAscending => eventsQuery
                    .OrderBy(e => e.Title)
                    .ThenBy(e => e.Id),

                EventSorting.TitleDescending => eventsQuery
                    .OrderByDescending(e => e.Title)
                    .ThenBy(e => e.Id),

                _ => eventsQuery
                    .OrderBy(e => e.StartDate)
                    .ThenBy(e => e.Id)
            };

            query.Events = await eventsQuery
                .Skip((query.CurrentPage - 1) *
                    EventQueryViewModel.EventsPerPage)
                .Take(EventQueryViewModel.EventsPerPage)
                .Select(e => new EventAllViewModel
                {
                    Id = e.Id,
                    Title = e.Title,
                    Description = e.Description,
                    ImageUrl = e.ImageUrl ?? string.Empty,
                    CategoryName = e.Category.Name,
                    VenueName = e.Venue.Name,
                    City = e.Venue.City,
                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                    Capacity = e.Capacity,
                    IsApproved = e.IsApproved,
                    IsCancelled = e.IsCancelled,
                    CreatedOn = e.CreatedOn,

                    ReservedSeats = dbContext.Reservations
    .Count(r =>
        r.EventId == e.Id &&
        !r.IsCancelled),

                    AverageRating = dbContext.Reviews
                        .Where(r => r.EventId == e.Id)
                        .Average(r => (double?)r.Rating) ?? 0,

                    ReviewCount = dbContext.Reviews
                        .Count(r => r.EventId == e.Id),

                    IsFavorite = userId != null &&
                        dbContext.FavoriteEvents.Any(fe =>
                            fe.EventId == e.Id &&
                            fe.UserId == userId)
                })
                .ToListAsync();

            query.Categories = await dbContext.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CategoryViewModel
                {
                    Id = c.Id,
                    Name = c.Name
                })
                .ToListAsync();

            query.Cities = await dbContext.Venues
                .AsNoTracking()
                .Select(v => v.City)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            return query;
        }

        public async Task<EventDetailsViewModel?> GetDetailsAsync(
            int eventId,
            string? userId = null)
        {
            return await dbContext.Events
                .AsNoTracking()
                .Where(e =>
                    e.Id == eventId &&
                    (e.IsApproved ||
                        (userId != null &&
                         e.OrganizerId == userId)))
                .Select(e => new EventDetailsViewModel
                {
                    Id = e.Id,
                    Title = e.Title,
                    Description = e.Description,
                    ImageUrl = e.ImageUrl ?? string.Empty,

                    CategoryName = e.Category.Name,

                    VenueName = e.Venue.Name,
                    VenueAddress = e.Venue.Address,
                    City = e.Venue.City,

                    StartDate = e.StartDate,
                    EndDate = e.EndDate,

                    Capacity = e.Capacity,

                    OrganizerId = e.OrganizerId,
                    OrganizerName =
                        e.Organizer.FirstName + " " +
                        e.Organizer.LastName,

                    IsApproved = e.IsApproved,
                    IsCancelled = e.IsCancelled,

                    ReservedSeats = dbContext.Reservations
                        .Count(r =>
                            r.EventId == e.Id &&
                            !r.IsCancelled),

                    AverageRating = dbContext.Reviews
                        .Where(r => r.EventId == e.Id)
                        .Average(r => (double?)r.Rating) ?? 0,

                    ReviewCount = dbContext.Reviews
                        .Count(r => r.EventId == e.Id),

                    IsFavorite = userId != null &&
                        dbContext.FavoriteEvents.Any(fe =>
                            fe.EventId == e.Id &&
                            fe.UserId == userId),

                    HasReservation = userId != null &&
                        dbContext.Reservations.Any(r =>
                            r.EventId == e.Id &&
                            r.UserId == userId &&
                            !r.IsCancelled),

                    IsOrganizer = userId != null &&
                        e.OrganizerId == userId
                })
                .FirstOrDefaultAsync();
        }

        public async Task<int> CreateAsync(
            EventFormViewModel model,
            string organizerId)
        {
            // Validate the form
            Validator.ValidateObject(
                model,
                new ValidationContext(model),
                validateAllProperties: true);

            // Check organizer
            if (string.IsNullOrWhiteSpace(organizerId))
            {
                throw new ArgumentException(
                    "Invalid organizer.");
            }

            bool organizerExists = await dbContext.Users
                .AnyAsync(u => u.Id == organizerId);

            if (!organizerExists)
            {
                throw new InvalidOperationException(
                    "Organizer does not exist.");
            }

            // Check category
            bool categoryExists = await dbContext.Categories
                .AnyAsync(c => c.Id == model.CategoryId);

            if (!categoryExists)
            {
                throw new InvalidOperationException(
                    "Selected category does not exist.");
            }

            // Check venue
            bool venueExists = await dbContext.Venues
                .AnyAsync(v => v.Id == model.VenueId);

            if (!venueExists)
            {
                throw new InvalidOperationException(
                    "Selected venue does not exist.");
            }

            // Convert dates to UTC
            DateTime startDate = ConvertEventDateToUtc(
                model.StartDate!.Value);

            DateTime endDate = ConvertEventDateToUtc(
                model.EndDate!.Value);

            ValidateSchedule(startDate, endDate, DateTime.UtcNow);

            var newEvent = CreatePendingEvent(model, organizerId, startDate, endDate, DateTime.UtcNow);

            await dbContext.Events.AddAsync(newEvent);

            await dbContext.SaveChangesAsync();

            return newEvent.Id;
        }

        internal static DateTime ConvertEventDateToUtc(
            DateTime date)
        {
            if (date.Kind == DateTimeKind.Utc)
            {
                return date;
            }

            TimeZoneInfo eventTimeZone =
                TimeZoneInfo.FindSystemTimeZoneById(
                    "FLE Standard Time");

            DateTime localDate = DateTime.SpecifyKind(
                date,
                DateTimeKind.Unspecified);

            if (eventTimeZone.IsInvalidTime(localDate))
            {
                throw new InvalidOperationException(
                    "The selected time is invalid.");
            }

            if (eventTimeZone.IsAmbiguousTime(localDate))
            {
                throw new InvalidOperationException(
                    "The selected time is ambiguous.");
            }

            return TimeZoneInfo.ConvertTimeToUtc(
                localDate,
                eventTimeZone);
        }

        public async Task<EventFormViewModel?> GetForEditAsync(
            int eventId,
            string organizerId)
        {
            DateTime now = DateTime.UtcNow;

            EventFormViewModel? model = await dbContext.Events
                .AsNoTracking()
                .Where(e =>
                    e.Id == eventId &&
                    e.OrganizerId == organizerId &&
                    !e.IsCancelled &&
                    e.StartDate > now)
                .Select(e => new EventFormViewModel
                {
                    Title = e.Title,
                    Description = e.Description,
                    ImageUrl = e.ImageUrl,
                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                    Capacity = e.Capacity,
                    CategoryId = e.CategoryId,
                    VenueId = e.VenueId
                })
                .FirstOrDefaultAsync();

            if (model == null)
            {
                return null;
            }

            model.StartDate = ConvertUtcToEventDate(
                model.StartDate!.Value);

            model.EndDate = ConvertUtcToEventDate(
                model.EndDate!.Value);

            model.Categories = await dbContext.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CategoryViewModel
                {
                    Id = c.Id,
                    Name = c.Name
                })
                .ToListAsync();

            model.Venues = await dbContext.Venues
                .AsNoTracking()
                .OrderBy(v => v.City)
                .ThenBy(v => v.Name)
                .Select(v => new VenueViewModel
                {
                    Id = v.Id,
                    Name = v.Name,
                    Address = v.Address,
                    City = v.City
                })
                .ToListAsync();

            return model;
        }

        internal static DateTime ConvertUtcToEventDate(
            DateTime date)
        {
            TimeZoneInfo eventTimeZone =
                TimeZoneInfo.FindSystemTimeZoneById(
                    "FLE Standard Time");

            DateTime utcDate = DateTime.SpecifyKind(
                date,
                DateTimeKind.Utc);

            return TimeZoneInfo.ConvertTimeFromUtc(
                utcDate,
                eventTimeZone);
        }

        public async Task<bool> EditAsync(
            int eventId,
            EventFormViewModel model,
            string organizerId)
        {
            Validator.ValidateObject(
                model,
                new ValidationContext(model),
                validateAllProperties: true);

            DateTime startDate = ConvertEventDateToUtc(
                model.StartDate!.Value);

            DateTime endDate = ConvertEventDateToUtc(
                model.EndDate!.Value);

            DateTime now = DateTime.UtcNow;

            ValidateSchedule(startDate, endDate, now);

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            Event? existingEvent = await dbContext.Events
                .FirstOrDefaultAsync(e =>
                    e.Id == eventId &&
                    e.OrganizerId == organizerId &&
                    !e.IsCancelled &&
                    e.StartDate > now);

            if (existingEvent == null)
            {
                return false;
            }

            bool categoryExists = await dbContext.Categories
                .AnyAsync(c => c.Id == model.CategoryId);

            if (!categoryExists)
            {
                throw new InvalidOperationException(
                    "Selected category does not exist.");
            }

            bool venueExists = await dbContext.Venues
                .AnyAsync(v => v.Id == model.VenueId);

            if (!venueExists)
            {
                throw new InvalidOperationException(
                    "Selected venue does not exist.");
            }

            int reservedSeats = await dbContext.Reservations
                .CountAsync(r =>
                    r.EventId == eventId &&
                    !r.IsCancelled);

            ApplyEdit(existingEvent, model, startDate, endDate, reservedSeats);

            await dbContext.SaveChangesAsync();

            await transaction.CommitAsync();

            return true;
        }

        public async Task<bool> CancelAsync(
            int eventId,
            string organizerId)
        {
            DateTime now = DateTime.UtcNow;

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            Event? existingEvent = await dbContext.Events
                .FirstOrDefaultAsync(e =>
                    e.Id == eventId &&
                    e.OrganizerId == organizerId &&
                    !e.IsCancelled &&
                    e.StartDate > now);

            if (existingEvent == null)
            {
                return false;
            }

            existingEvent.IsCancelled = true;

            await dbContext.Reservations
                .Where(r =>
                    r.EventId == eventId &&
                    !r.IsCancelled)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(r => r.IsCancelled, true)
                    .SetProperty(r => r.CancelledOn, (DateTime?)now));

            await dbContext.SaveChangesAsync();

            await transaction.CommitAsync();

            return true;
        }

        public async Task<IEnumerable<EventAllViewModel>>
            GetMyEventsAsync(string organizerId)
        {
            return await dbContext.Events
                .AsNoTracking()
                .Where(e => e.OrganizerId == organizerId)
                .OrderByDescending(e => e.CreatedOn)
                .ThenByDescending(e => e.Id)
                .Select(e => new EventAllViewModel
                {
                    Id = e.Id,
                    Title = e.Title,
                    Description = e.Description,
                    ImageUrl = e.ImageUrl ?? string.Empty,

                    CategoryName = e.Category.Name,

                    VenueName = e.Venue.Name,
                    City = e.Venue.City,

                    StartDate = e.StartDate,
                    EndDate = e.EndDate,
                    CreatedOn = e.CreatedOn,

                    Capacity = e.Capacity,

                    IsApproved = e.IsApproved,
                    IsCancelled = e.IsCancelled,

                    ReservedSeats = dbContext.Reservations
                        .Count(r =>
                            r.EventId == e.Id &&
                            !r.IsCancelled),

                    AverageRating = dbContext.Reviews
                        .Where(r => r.EventId == e.Id)
                        .Average(r => (double?)r.Rating) ?? 0,

                    ReviewCount = dbContext.Reviews
                        .Count(r => r.EventId == e.Id),

                    IsFavorite = dbContext.FavoriteEvents
                        .Any(fe =>
                            fe.EventId == e.Id &&
                            fe.UserId == organizerId)
                })
                .ToListAsync();
        }


        internal static void ValidateSchedule(DateTime startDate, DateTime endDate, DateTime now)
        {
            if (startDate <= now)
            {
                throw new InvalidOperationException(
                    "The event must start in the future.");
            }

            if (endDate <= startDate)
            {
                throw new InvalidOperationException(
                    "The end date must be after the start date.");
            }
        }

        internal static Event CreatePendingEvent(
            EventFormViewModel model, string organizerId, DateTime startDate, DateTime endDate, DateTime now)
        {
            return new Event
            {
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),

                ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl)
                    ? null
                    : model.ImageUrl.Trim(),

                StartDate = startDate,
                EndDate = endDate,

                Capacity = model.Capacity,
                CategoryId = model.CategoryId,
                VenueId = model.VenueId,

                OrganizerId = organizerId,

                CreatedOn = now,
                IsApproved = false,
                IsCancelled = false
            };
        }

        internal static void ApplyEdit(
            Event existingEvent, EventFormViewModel model, DateTime startDate, DateTime endDate, int reservedSeats)
        {
            if (model.Capacity < reservedSeats)
            {
                throw new InvalidOperationException(
                    "Capacity cannot be lower than the number of active reservations.");
            }

            if (reservedSeats > 0 &&
                (existingEvent.StartDate != startDate ||
                 existingEvent.EndDate != endDate ||
                 existingEvent.VenueId != model.VenueId))
            {
                throw new InvalidOperationException(
                    "The date or venue cannot be changed while active reservations exist.");
            }

            existingEvent.Title = model.Title.Trim();
            existingEvent.Description = model.Description.Trim();

            existingEvent.ImageUrl =
                string.IsNullOrWhiteSpace(model.ImageUrl)
                    ? null
                    : model.ImageUrl.Trim();

            existingEvent.StartDate = startDate;
            existingEvent.EndDate = endDate;
            existingEvent.Capacity = model.Capacity;
            existingEvent.CategoryId = model.CategoryId;
            existingEvent.VenueId = model.VenueId;

            existingEvent.IsApproved = false;
        }
    }
}
