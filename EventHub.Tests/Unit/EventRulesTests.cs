using EventHub.Data.Models;
using EventHub.Services.Implementations;
using EventHub.Web.ViewModels.Event;

namespace EventHub.Tests.Unit;

[Trait("Category", "Unit")]
public sealed class EventRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Start = Now.AddDays(1);
    private static readonly DateTime End = Start.AddHours(2);

    [Theory]
    [InlineData(-1, 2, "The event must start in the future.")]
    [InlineData(0, 2, "The event must start in the future.")]
    [InlineData(1, 1, "The end date must be after the start date.")]
    [InlineData(2, 1, "The end date must be after the start date.")]
    public void Schedule_requires_strict_date_order(int start, int end, string expected)
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => EventService.ValidateSchedule(Now.AddHours(start), Now.AddHours(end), Now));

        Assert.Equal(expected, error.Message);
    }

    [Fact]
    public void Future_schedule_with_a_later_end_is_valid() =>
        EventService.ValidateSchedule(Start, End, Now);

    [Theory]
    [InlineData(1, 2)]
    [InlineData(7, 3)]
    public void Event_dates_use_bulgarian_time_with_seasonal_offset(int month, int offset)
    {
        var utc = new DateTime(2026, month, 15, 10, 0, 0, DateTimeKind.Utc);
        var local = new DateTime(2026, month, 15, 10 + offset, 0, 0, DateTimeKind.Unspecified);

        Assert.Equal(utc, EventService.ConvertEventDateToUtc(local));
        Assert.Equal(DateTimeKind.Utc, EventService.ConvertEventDateToUtc(local).Kind);
        Assert.Equal(utc, EventService.ConvertEventDateToUtc(utc));
        Assert.Equal(local, EventService.ConvertUtcToEventDate(utc));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("  ", null)]
    [InlineData(" https://example.com/cover.jpg ", "https://example.com/cover.jpg")]
    public void Creation_normalizes_input_and_marks_the_event_pending(string? provided, string? expected)
    {
        var model = BuildForm(provided);
        var item = EventService.CreatePendingEvent(model, "owner", Start, End, Now);

        Assert.Equal("New event", item.Title);
        Assert.Equal("Edited description for the event.", item.Description);
        Assert.Equal(expected, item.ImageUrl);
        Assert.Equal("owner", item.OrganizerId);
        Assert.Equal(Start, item.StartDate);
        Assert.Equal(End, item.EndDate);
        Assert.Equal(Now, item.CreatedOn);
        Assert.Equal(8, item.Capacity);
        Assert.Equal(2, item.CategoryId);
        Assert.Equal(3, item.VenueId);
        Assert.False(item.IsApproved);
        Assert.False(item.IsCancelled);
    }

    [Theory]
    [InlineData(9, 0, 0, 3)]
    [InlineData(1, 1, 0, 3)]
    [InlineData(1, 0, 1, 3)]
    [InlineData(1, 0, 0, 4)]
    public void Ineligible_edit_does_not_change_the_persisted_state(
        int reservedSeats, int startDelta, int endDelta, int venue)
    {
        var item = BuildPublishedEvent();
        var model = BuildForm();
        model.VenueId = venue;

        Assert.Throws<InvalidOperationException>(() => EventService.ApplyEdit(
            item, model, Start.AddMinutes(startDelta), End.AddMinutes(endDelta), reservedSeats));

        Assert.True(item.IsApproved);
        Assert.Equal("Published title", item.Title);
        Assert.Equal(Start, item.StartDate);
        Assert.Equal(End, item.EndDate);
        Assert.Equal(3, item.VenueId);
        Assert.Equal(12, item.Capacity);
    }

    [Theory]
    [InlineData(0, 1, 4, null, null)]
    [InlineData(8, 0, 3, " https://example.com/new.jpg ", "https://example.com/new.jpg")]
    public void Eligible_edit_preserves_the_owner_and_requires_new_approval(
        int reservedSeats, int dateDelta, int venue, string? provided, string? expected)
    {
        var item = BuildPublishedEvent();
        var model = BuildForm(provided);
        model.VenueId = venue;
        var start = Start.AddHours(dateDelta);
        var end = End.AddHours(dateDelta);

        EventService.ApplyEdit(item, model, start, end, reservedSeats);

        Assert.False(item.IsApproved);
        Assert.Equal("owner", item.OrganizerId);
        Assert.Equal(Now, item.CreatedOn);
        Assert.Equal("New event", item.Title);
        Assert.Equal("Edited description for the event.", item.Description);
        Assert.Equal(start, item.StartDate);
        Assert.Equal(end, item.EndDate);
        Assert.Equal(venue, item.VenueId);
        Assert.Equal(2, item.CategoryId);
        Assert.Equal(8, item.Capacity);
        Assert.Equal(expected, item.ImageUrl);
    }

    private static EventFormViewModel BuildForm(string? image = null) => new()
    {
        Title = " New event ",
        Description = " Edited description for the event. ",
        Capacity = 8,
        CategoryId = 2,
        VenueId = 3,
        ImageUrl = image
    };

    private static Event BuildPublishedEvent() => new()
    {
        Title = "Published title",
        OrganizerId = "owner",
        StartDate = Start,
        EndDate = End,
        CreatedOn = Now,
        VenueId = 3,
        Capacity = 12,
        IsApproved = true
    };
}
