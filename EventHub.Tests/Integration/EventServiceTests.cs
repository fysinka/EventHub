using EventHub.Services.Implementations;
using EventHub.Tests.Infrastructure;
using EventHub.Web.ViewModels.Event;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Trait("Category", "Integration")]
public class EventServiceTests : SqlServerTest
{
    private EventService Service => new(Db);

    [Fact]
    public async Task Catalog_combines_search_category_city_and_public_visibility()
    {
        var match = AddEvent("Workshop in the city");
        AddEvent("Workshop in a different category", category: 2);
        AddEvent("Workshop in another city", venue: 2);
        AddEvent("Workshop awaiting approval", approved: false);
        AddEvent("Workshop cancelled", cancelled: true);
        AddEvent("Workshop completed", startsInDays: -2);
        AddEvent("Unrelated lecture");
        await SaveAsync();
        var city = await Db.Venues.Where(v => v.Id == 1).Select(v => v.City).SingleAsync(Cancellation);
        var query = new EventQueryViewModel { SearchTerm = " Workshop ", CategoryId = 1, City = $" {city} " };

        var result = await Service.GetAllAsync(query);

        Assert.Equal(1, result.TotalEvents);
        Assert.Equal(match.Id, Assert.Single(result.Events).Id);
    }

    [Theory]
    [InlineData(EventSorting.Upcoming, "Beta,Gamma,Alpha")]
    [InlineData(EventSorting.Newest, "Alpha,Gamma,Beta")]
    [InlineData(EventSorting.HighestRated, "Beta,Alpha,Gamma")]
    [InlineData(EventSorting.MostPopular, "Gamma,Alpha,Beta")]
    [InlineData(EventSorting.TitleAscending, "Alpha,Beta,Gamma")]
    [InlineData(EventSorting.TitleDescending, "Gamma,Beta,Alpha")]
    public async Task Catalog_orders_results_by_the_selected_criterion(EventSorting sorting, string expectedOrder)
    {
        var alpha = AddEvent("Alpha", startsInDays: 9);
        var beta = AddEvent("Beta", startsInDays: 5);
        var gamma = AddEvent("Gamma", startsInDays: 7);
        alpha.CreatedOn = Now.AddDays(-1);
        beta.CreatedOn = Now.AddDays(-3);
        gamma.CreatedOn = Now.AddDays(-2);
        AddReview(alpha, rating: 3);
        AddReview(beta, rating: 5);
        AddReservation(alpha);
        AddReservation(gamma);
        AddReservation(gamma, SecondReader);
        AddReservation(beta, cancelled: true);
        await SaveAsync();

        var result = await Service.GetAllAsync(new EventQueryViewModel { Sorting = sorting });

        Assert.Equal(expectedOrder.Split(','), result.Events.Select(item => item.Title));
    }

    [Theory]
    [InlineData(0, 1, 0, 9)]
    [InlineData(2, 2, 9, 2)]
    [InlineData(100, 2, 9, 2)]
    public async Task Catalog_clamps_pages_and_returns_only_the_requested_slice(
        int requested, int actual, int firstIndex, int length)
    {
        var events = Enumerable.Range(0, 11)
            .Select(index => AddEvent($"Event {index:D2}")).ToArray();
        await SaveAsync();

        var result = await Service.GetAllAsync(new EventQueryViewModel
        {
            CurrentPage = requested, Sorting = EventSorting.TitleAscending
        });

        Assert.Equal(11, result.TotalEvents);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(actual, result.CurrentPage);
        Assert.Equal(events.Skip(firstIndex).Take(length).Select(entity => entity.Id),
            result.Events.Select(item => item.Id));
    }

    [Fact]
    public async Task Details_expose_pending_events_only_to_their_organizer()
    {
        var entity = AddEvent(approved: false);
        await SaveAsync();

        Assert.Null(await Service.GetDetailsAsync(entity.Id));
        Assert.Null(await Service.GetDetailsAsync(entity.Id, Reader));
        var details = Assert.IsType<EventDetailsViewModel>(await Service.GetDetailsAsync(entity.Id, Organizer));
        Assert.Equal(entity.Id, details.Id);
        Assert.True(details.IsOrganizer);
        Assert.Null(await Service.GetDetailsAsync(MissingId, Organizer));
    }

    [Fact]
    public async Task Details_project_ratings_active_reservations_and_user_specific_flags()
    {
        var entity = AddEvent();
        AddReservation(entity);
        AddReservation(entity, SecondReader, cancelled: true);
        AddReview(entity, rating: 5);
        AddReview(entity, SecondReader, rating: 3);
        Db.FavoriteEvents.Add(new() { Event = entity, UserId = Reader, AddedOn = Now });
        await SaveAsync();

        var details = Assert.IsType<EventDetailsViewModel>(await Service.GetDetailsAsync(entity.Id, Reader));

        Assert.Equal(4d, details.AverageRating);
        Assert.Equal(2, details.ReviewCount);
        Assert.Equal(1, details.ReservedSeats);
        Assert.True(details.IsFavorite);
        Assert.True(details.HasReservation);
        Assert.False(details.IsOrganizer);
        Assert.False(Assert.IsType<EventDetailsViewModel>(
            await Service.GetDetailsAsync(entity.Id, SecondReader)).HasReservation);
        Assert.True(Assert.Single((await Service.GetAllAsync(new(), Reader)).Events).IsFavorite);
    }

    [Fact]
    public async Task Organizer_list_and_ownership_checks_are_scoped_to_the_owner()
    {
        var owned = AddEvent(approved: false);
        var other = AddEvent(owner: SecondReader);
        await SaveAsync();

        var result = await Service.GetMyEventsAsync(Organizer);

        Assert.Equal(owned.Id, Assert.Single(result).Id);
        Assert.True(await Service.ExistsAsync(other.Id));
        Assert.False(await Service.ExistsAsync(MissingId));
        Assert.True(await Service.IsOrganizerAsync(owned.Id, Organizer));
        Assert.False(await Service.IsOrganizerAsync(other.Id, Organizer));
    }

    [Fact]
    public async Task Create_trims_text_converts_local_dates_and_marks_event_pending()
    {
        var january = new DateTime(Now.Year + 1, 1, 15, 17, 0, 0);
        var model = NewForm();
        model.Title = "  Upcoming workshop  ";
        model.StartDate = january;
        model.EndDate = january.AddHours(2);
        model.ImageUrl = "https://example.test/workshop.png";

        var id = await Service.CreateAsync(model, Organizer);

        var stored = await Db.Events.AsNoTracking().SingleAsync(entity => entity.Id == id, Cancellation);
        Assert.Equal("Upcoming workshop", stored.Title);
        Assert.Equal(january.AddHours(-2), stored.StartDate);
        Assert.Equal(january, stored.EndDate);
        Assert.Equal(model.ImageUrl, stored.ImageUrl);
        Assert.Equal(Organizer, stored.OrganizerId);
        Assert.False(stored.IsApproved);
        Assert.False(stored.IsCancelled);
    }

    [Theory]
    [InlineData(MissingUser, 1, 1, 5)]
    [InlineData(Organizer, MissingId, 1, 5)]
    [InlineData(Organizer, 1, MissingId, 5)]
    [InlineData(Organizer, 1, 1, -3)]
    public async Task Create_rejects_missing_references_or_past_start(string owner, int category, int venue,
        int startsInDays)
    {
        var model = NewForm(startsInDays);
        model.CategoryId = category;
        model.VenueId = venue;

        await Assert.ThrowsAsync<InvalidOperationException>(() => Service.CreateAsync(model, owner));

        Assert.False(await Db.Events.AnyAsync(Cancellation));
    }

    [Fact]
    public async Task Edit_of_owned_event_updates_fields_and_requires_approval_again()
    {
        var entity = AddEvent();
        await SaveAsync();
        var form = Assert.IsType<EventFormViewModel>(await Service.GetForEditAsync(entity.Id, Organizer));
        Assert.Contains(form.Categories, option => option.Id == entity.CategoryId);
        Assert.Contains(form.Venues, option => option.Id == entity.VenueId);
        form.Title = "  Updated workshop  ";
        form.Capacity = 12;

        var updated = await Service.EditAsync(entity.Id, form, Organizer);

        Assert.True(updated);
        var stored = await Db.Events.AsNoTracking().SingleAsync(Cancellation);
        Assert.Equal("Updated workshop", stored.Title);
        Assert.Equal(12, stored.Capacity);
        Assert.Equal(entity.StartDate, stored.StartDate);
        Assert.False(stored.IsApproved);
    }

    [Fact]
    public async Task Another_organizer_cannot_load_the_edit_form_or_change_the_event()
    {
        var entity = AddEvent();
        await SaveAsync();
        var replacement = NewForm();

        var edited = await Service.EditAsync(entity.Id, replacement, SecondReader);

        Assert.False(edited);
        Assert.Null(await Service.GetForEditAsync(entity.Id, SecondReader));
        Assert.Equal(entity.Title, (await Db.Events.AsNoTracking().SingleAsync(Cancellation)).Title);
    }

    [Theory]
    [InlineData("capacity")]
    [InlineData("start")]
    [InlineData("venue")]
    [InlineData("category missing")]
    [InlineData("venue missing")]
    public async Task Edit_rejects_an_invalid_change_without_modifying_a_booked_event(string change)
    {
        var entity = AddEvent();
        AddReservation(entity);
        AddReservation(entity, SecondReader);
        await SaveAsync();
        var form = Assert.IsType<EventFormViewModel>(await Service.GetForEditAsync(entity.Id, Organizer));
        switch (change)
        {
            case "capacity": form.Capacity = 1; break;
            case "start": form.StartDate = form.StartDate!.Value.AddMinutes(15); break;
            case "venue": form.VenueId = 2; break;
            case "category missing": form.CategoryId = MissingId; break;
            case "venue missing": form.VenueId = MissingId; break;
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => Service.EditAsync(entity.Id, form, Organizer));

        var stored = await Db.Events.AsNoTracking().SingleAsync(Cancellation);
        Assert.Equal(entity.Capacity, stored.Capacity);
        Assert.Equal(entity.StartDate, stored.StartDate);
        Assert.Equal(entity.VenueId, stored.VenueId);
        Assert.Equal(entity.CategoryId, stored.CategoryId);
        Assert.True(stored.IsApproved);
    }

    [Fact]
    public async Task Cancel_marks_active_reservations_and_preserves_existing_cancellation_history()
    {
        var entity = AddEvent();
        var active = AddReservation(entity);
        var cancelled = AddReservation(entity, SecondReader, cancelled: true);
        await SaveAsync();

        var result = await Service.CancelAsync(entity.Id, Organizer);

        Assert.True(result);
        Assert.True((await Db.Events.AsNoTracking().SingleAsync(Cancellation)).IsCancelled);
        var bookings = await Db.Reservations.AsNoTracking().ToDictionaryAsync(row => row.Id, Cancellation);
        Assert.True(bookings[active.Id].IsCancelled);
        Assert.NotNull(bookings[active.Id].CancelledOn);
        Assert.Equal(cancelled.CancelledOn, bookings[cancelled.Id].CancelledOn);
        Assert.False(await Service.CancelAsync(entity.Id, Organizer));
    }

    [Fact]
    public async Task Cancel_rejects_foreign_and_already_started_events()
    {
        var foreign = AddEvent(owner: SecondReader);
        var started = AddEvent(startsInDays: -1);
        await SaveAsync();

        Assert.False(await Service.CancelAsync(foreign.Id, Organizer));
        Assert.False(await Service.CancelAsync(started.Id, Organizer));
        Assert.False(await Db.Events.AnyAsync(entity => entity.IsCancelled, Cancellation));
    }

    private EventFormViewModel NewForm(int startsInDays = 5) => new()
    {
        Title = "A new workshop",
        Description = "A detailed description of the upcoming workshop.",
        Capacity = 5,
        CategoryId = 1,
        VenueId = 1,
        StartDate = Now.AddDays(startsInDays),
        EndDate = Now.AddDays(startsInDays).AddHours(2)
    };
}
