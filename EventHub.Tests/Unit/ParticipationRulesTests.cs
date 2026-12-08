using EventHub.Data.Models;
using EventHub.Services.Implementations;
using EventHub.Web.ViewModels.Favorite;
using EventHub.Web.ViewModels.Reservation;
using EventHub.Web.ViewModels.Review;

namespace EventHub.Tests.Unit;

[Trait("Category", "Unit")]
public sealed class ParticipationRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    private const string Organizer = "organizer";
    private const string Attendee = "attendee";

    [Theory]
    [InlineData(true, false, false, 1, false, ReservationResult.EventNotFound)]
    [InlineData(false, true, false, 0, true, ReservationResult.EventCancelled)]
    [InlineData(false, false, false, 0, true, ReservationResult.EventNotApproved)]
    [InlineData(false, false, true, 0, true, ReservationResult.EventAlreadyStarted)]
    [InlineData(false, false, true, -1, false, ReservationResult.EventAlreadyStarted)]
    [InlineData(false, false, true, 1, true, ReservationResult.CannotReserveOwnEvent)]
    [InlineData(false, false, true, 1, false, ReservationResult.Success)]
    public void Reservation_checks_event_state_and_owner_in_order(
        bool missing, bool cancelled, bool approved, int startsInMinutes, bool own, ReservationResult expected)
    {
        var item = missing ? null : BuildEvent(cancelled, approved, startsInMinutes);

        var result = ReservationService.CheckEventForReservation(item, own ? Organizer : Attendee, Now);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, 1, true)]
    [InlineData(4, 5, true)]
    [InlineData(5, 5, false)]
    [InlineData(6, 5, false)]
    public void Capacity_requires_at_least_one_free_seat(int occupied, int capacity, bool expected) =>
        Assert.Equal(expected, ReservationService.HasCapacity(occupied, capacity));

    [Theory]
    [InlineData(true, false, false, 1, ReservationResult.ReservationNotFound)]
    [InlineData(false, true, true, 0, ReservationResult.ReservationAlreadyCancelled)]
    [InlineData(false, false, true, 0, ReservationResult.EventCancelled)]
    [InlineData(false, false, false, 0, ReservationResult.CannotCancelReservation)]
    [InlineData(false, false, false, -1, ReservationResult.CannotCancelReservation)]
    [InlineData(false, false, false, 1, ReservationResult.Success)]
    public void Cancellation_preserves_history_unless_the_reservation_is_eligible(
        bool missing, bool cancelled, bool eventCancelled, int startsInMinutes, ReservationResult expected)
    {
        var reservation = missing ? null : ReservationService.CreateReservation(42, Attendee, Now.AddDays(-1));
        var previousCancellation = cancelled ? Now.AddHours(-2) : (DateTime?)null;
        if (reservation is not null)
        {
            reservation.Event = BuildEvent(eventCancelled, approved: true, startsInMinutes);
            reservation.IsCancelled = cancelled;
            reservation.CancelledOn = previousCancellation;
        }

        Assert.Equal(expected, ReservationService.CancelReservation(reservation, Now));

        if (reservation is not null)
        {
            Assert.Equal(42, reservation.EventId);
            Assert.Equal(Attendee, reservation.UserId);
            Assert.Equal(Now.AddDays(-1), reservation.ReservedOn);
            Assert.Equal(expected == ReservationResult.Success || cancelled, reservation.IsCancelled);
            Assert.Equal(expected == ReservationResult.Success ? Now : previousCancellation, reservation.CancelledOn);
        }
    }

    [Theory]
    [InlineData(true, false, false, 1, FavoriteResult.EventNotFound)]
    [InlineData(false, true, false, 0, FavoriteResult.EventCancelled)]
    [InlineData(false, false, false, 0, FavoriteResult.EventNotApproved)]
    [InlineData(false, false, true, 0, FavoriteResult.EventAlreadyStarted)]
    [InlineData(false, false, true, -1, FavoriteResult.EventAlreadyStarted)]
    [InlineData(false, false, true, 1, FavoriteResult.Success)]
    public void Favorites_allow_future_published_events(
        bool missing, bool cancelled, bool approved, int startsInMinutes, FavoriteResult expected)
    {
        var item = missing ? null : BuildEvent(cancelled, approved, startsInMinutes);

        Assert.Equal(expected, FavoriteService.CheckEventForFavorite(item, Now));
    }

    [Fact]
    public void Favorite_records_the_requesting_attendee_event_and_timestamp()
    {
        var favorite = FavoriteService.CreateFavorite(42, Attendee, Now);

        Assert.Equal(42, favorite.EventId);
        Assert.Equal(Attendee, favorite.UserId);
        Assert.Equal(Now, favorite.AddedOn);
    }

    [Theory]
    [InlineData(true, false, false, 0, true, ReviewResult.EventNotFound)]
    [InlineData(false, true, false, 1, true, ReviewResult.EventCancelled)]
    [InlineData(false, false, false, 1, true, ReviewResult.EventNotApproved)]
    [InlineData(false, false, true, 1, true, ReviewResult.EventNotEnded)]
    [InlineData(false, false, true, 0, true, ReviewResult.CannotReviewOwnEvent)]
    [InlineData(false, false, true, 0, false, ReviewResult.Success)]
    [InlineData(false, false, true, -1, false, ReviewResult.Success)]
    public void Review_requires_a_completed_public_event_and_a_different_author(
        bool missing, bool cancelled, bool approved, int endedInMinutes, bool own, ReviewResult expected)
    {
        var item = missing ? null : BuildEvent(cancelled, approved, endedInMinutes - 60);
        if (item is not null)
        {
            item.EndDate = Now.AddMinutes(endedInMinutes);
        }

        Assert.Equal(expected, ReviewService.CheckEventForReview(item, own ? Organizer : Attendee, Now));
    }

    [Fact]
    public void Review_edit_trims_the_comment_and_preserves_creation_and_ownership()
    {
        var created = ReviewService.CreateReview(42, Attendee,
            new ReviewFormViewModel { Rating = 1, Comment = " Initial review with details. " }, Now);
        Assert.Equal("Initial review with details.", created.Comment);
        Assert.Equal(1, created.Rating);
        Assert.Null(created.ModifiedOn);

        ReviewService.ApplyEdit(created,
            new ReviewFormViewModel { Rating = 5, Comment = " Updated review with details. " }, Now.AddMinutes(1));

        Assert.Equal(42, created.EventId);
        Assert.Equal(Attendee, created.UserId);
        Assert.Equal(5, created.Rating);
        Assert.Equal("Updated review with details.", created.Comment);
        Assert.Equal(Now, created.CreatedOn);
        Assert.Equal(Now.AddMinutes(1), created.ModifiedOn);
    }

    private static Event BuildEvent(bool cancelled, bool approved, int startsInMinutes) => new()
    {
        IsCancelled = cancelled,
        IsApproved = approved,
        OrganizerId = Organizer,
        StartDate = Now.AddMinutes(startsInMinutes)
    };
}
