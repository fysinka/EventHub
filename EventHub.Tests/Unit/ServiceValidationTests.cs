using System.ComponentModel.DataAnnotations;
using EventHub.Data;
using EventHub.Services.Implementations;
using EventHub.Web.ViewModels.Event;
using EventHub.Web.ViewModels.Favorite;
using EventHub.Web.ViewModels.Reservation;
using EventHub.Web.ViewModels.Review;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Unit;

[Trait("Category", "Unit")]
public class ServiceValidationTests
{
    // An unconfigured context fails if a validation path tries to access the database.
    private static ApplicationDbContext NewContext() => new(new DbContextOptions<ApplicationDbContext>());

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Reservation_rejects_a_blank_attendee(string attendee)
    {
        await using var db = NewContext();

        Assert.Equal(ReservationResult.UserNotFound, await new ReservationService(db).ReserveAsync(1, attendee));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Favorite_rejects_a_blank_attendee(string attendee)
    {
        await using var db = NewContext();

        Assert.Equal(FavoriteResult.UserNotFound, await new FavoriteService(db).AddAsync(1, attendee));
    }

    [Theory]
    [InlineData(0, "A sufficiently long comment.")]
    [InlineData(6, "A sufficiently long comment.")]
    [InlineData(4, "short")]
    [InlineData(4, "             ")]
    public async Task Review_rejects_invalid_rating_or_comment_on_create_and_edit(int rating, string comment)
    {
        await using var db = NewContext();
        var service = new ReviewService(db);
        var form = new ReviewFormViewModel { Rating = rating, Comment = comment };

        Assert.Equal(ReviewResult.InvalidData, await service.CreateAsync(1, "reader", form));
        Assert.Equal(ReviewResult.InvalidData, await service.EditAsync(1, "reader", form));
    }

    [Theory]
    [InlineData("title", nameof(EventFormViewModel.Title))]
    [InlineData("description", nameof(EventFormViewModel.Description))]
    [InlineData("capacity", nameof(EventFormViewModel.Capacity))]
    [InlineData("missing start", nameof(EventFormViewModel.StartDate))]
    [InlineData("missing end", nameof(EventFormViewModel.EndDate))]
    [InlineData("same date", nameof(EventFormViewModel.EndDate))]
    [InlineData("end before start", nameof(EventFormViewModel.EndDate))]
    public async Task Event_rejects_invalid_form_fields_on_create_and_edit(string invalidField, string memberName)
    {
        await using var db = NewContext();
        var service = new EventService(db);
        var form = NewForm();
        switch (invalidField)
        {
            case "title": form.Title = "   "; break;
            case "description": form.Description = "short"; break;
            case "capacity": form.Capacity = 0; break;
            case "missing start": form.StartDate = null; break;
            case "missing end": form.EndDate = null; break;
            case "same date": form.EndDate = form.StartDate; break;
            case "end before start": form.EndDate = form.StartDate!.Value.AddHours(-1); break;
        }

        var create = await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(form, "organizer"));
        var edit = await Assert.ThrowsAsync<ValidationException>(() => service.EditAsync(1, form, "organizer"));

        Assert.Contains(memberName, create.ValidationResult.MemberNames);
        Assert.Contains(memberName, edit.ValidationResult.MemberNames);
    }

    [Fact]
    public async Task Create_event_rejects_a_blank_organizer()
    {
        await using var db = NewContext();

        await Assert.ThrowsAsync<ArgumentException>(() => new EventService(db).CreateAsync(NewForm(), " "));
    }

    [Fact]
    public async Task Edit_event_rejects_a_past_start()
    {
        await using var db = NewContext();
        var form = NewForm();
        form.StartDate = DateTime.UtcNow.AddDays(-3);
        form.EndDate = form.StartDate.Value.AddHours(2);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new EventService(db).EditAsync(1, form, "organizer"));

        Assert.Equal("The event must start in the future.", error.Message);
    }

    [Theory]
    [InlineData(3, 31, "The selected time is invalid.")]
    [InlineData(10, 27, "The selected time is ambiguous.")]
    public async Task Edit_rejects_nonexistent_and_ambiguous_local_times_at_clock_changes(
        int month, int day, string expectedMessage)
    {
        await using var db = NewContext();
        var form = NewForm();
        var local = new DateTime(2024, month, day, 3, 30, 0);
        form.StartDate = local;
        form.EndDate = local.AddHours(2);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => new EventService(db).EditAsync(1, form, "organizer"));

        Assert.Equal(expectedMessage, error.Message);
    }

    private static EventFormViewModel NewForm()
    {
        var start = DateTime.UtcNow.AddDays(5);
        return new EventFormViewModel
        {
            Title = "A valid event",
            Description = "A sufficiently long description for validation.",
            Capacity = 3,
            CategoryId = 1,
            VenueId = 1,
            StartDate = start,
            EndDate = start.AddHours(2)
        };
    }
}
