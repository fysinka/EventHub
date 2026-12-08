using System.Data.Common;
using EventHub.Services.Implementations;
using EventHub.Tests.Infrastructure;
using EventHub.Web.ViewModels.Reservation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EventHub.Tests.Integration;

[Trait("Category", "Integration")]
public class ReservationServiceTests : SqlServerTest
{
    private ReservationService Service => new(Db);

    [Fact]
    public async Task Reserve_records_the_attendee_and_reduces_available_seats()
    {
        var entity = AddEvent(capacity: 2);
        await SaveAsync();

        var outcome = await Service.ReserveAsync(entity.Id, Reader);

        Assert.Equal(ReservationResult.Success, outcome);
        Assert.True(await Service.HasActiveReservationAsync(entity.Id, Reader));
        Assert.False(await Service.HasActiveReservationAsync(entity.Id, SecondReader));
        Assert.Equal(1, await Service.GetAvailableSeatsAsync(entity.Id));
        var reservation = Assert.Single(await Service.GetMyReservationsAsync(Reader));
        Assert.Equal(entity.Id, reservation.EventId);
        Assert.Equal(entity.Title, reservation.EventTitle);
        Assert.Empty(await Service.GetMyReservationsAsync(SecondReader));
    }

    [Fact]
    public async Task Reserve_rejects_an_existing_active_reservation_before_checking_capacity()
    {
        var entity = AddEvent(capacity: 1);
        AddReservation(entity);
        await SaveAsync();

        var outcome = await Service.ReserveAsync(entity.Id, Reader);

        Assert.Equal(ReservationResult.AlreadyReserved, outcome);
        Assert.Equal(1, await Db.Reservations.CountAsync(Cancellation));
    }

    [Fact]
    public async Task Reserve_rejects_a_different_attendee_when_the_event_is_full()
    {
        var entity = AddEvent(capacity: 1);
        AddReservation(entity);
        await SaveAsync();

        var outcome = await Service.ReserveAsync(entity.Id, SecondReader);

        Assert.Equal(ReservationResult.NoAvailableSeats, outcome);
        Assert.Equal(0, await Service.GetAvailableSeatsAsync(entity.Id));
        Assert.False(await Service.HasActiveReservationAsync(entity.Id, SecondReader));
    }

    [Theory]
    [InlineData(true, true, 5, Reader, ReservationResult.EventCancelled)]
    [InlineData(false, false, 5, Reader, ReservationResult.EventNotApproved)]
    [InlineData(true, false, -2, Reader, ReservationResult.EventAlreadyStarted)]
    [InlineData(true, false, 5, Organizer, ReservationResult.CannotReserveOwnEvent)]
    [InlineData(true, false, 5, MissingUser, ReservationResult.UserNotFound)]
    public async Task Reserve_refuses_an_ineligible_request(bool approved, bool cancelled, int startsInDays,
        string user, ReservationResult expected)
    {
        var entity = AddEvent(approved: approved, cancelled: cancelled, startsInDays: startsInDays);
        await SaveAsync();

        var outcome = await Service.ReserveAsync(entity.Id, user);

        Assert.Equal(expected, outcome);
        Assert.Empty(await Db.Reservations.ToListAsync(Cancellation));
        if (cancelled || !approved || startsInDays < 0)
        {
            Assert.Equal(0, await Service.GetAvailableSeatsAsync(entity.Id));
        }
    }

    [Fact]
    public async Task Missing_event_has_no_seats_and_cannot_be_booked()
    {
        Assert.Equal(ReservationResult.EventNotFound, await Service.ReserveAsync(MissingId, Reader));
        Assert.Equal(0, await Service.GetAvailableSeatsAsync(MissingId));
    }

    [Fact]
    public async Task Cancel_preserves_history_and_allows_the_attendee_to_book_again()
    {
        var entity = AddEvent(capacity: 1);
        var original = AddReservation(entity);
        await SaveAsync();

        var cancellation = await Service.CancelAsync(original.Id, Reader);

        Assert.Equal(ReservationResult.Success, cancellation);
        Assert.False(await Service.HasActiveReservationAsync(entity.Id, Reader));
        Assert.Equal(1, await Service.GetAvailableSeatsAsync(entity.Id));
        Assert.Equal(ReservationResult.Success, await Service.ReserveAsync(entity.Id, Reader));
        var rows = (await Service.GetMyReservationsAsync(Reader)).ToArray();
        Assert.Equal(2, rows.Length);
        Assert.False(rows[0].IsCancelled);
        Assert.Equal(original.Id, rows[1].Id);
        Assert.True(rows[1].IsCancelled);
        Assert.NotNull(rows[1].CancelledOn);
    }

    [Fact]
    public async Task Cancel_cannot_modify_a_reservation_owned_by_another_attendee()
    {
        var original = AddReservation(AddEvent());
        await SaveAsync();

        var outcome = await Service.CancelAsync(original.Id, SecondReader);

        Assert.Equal(ReservationResult.ReservationNotFound, outcome);
        Assert.False((await Db.Reservations.AsNoTracking().SingleAsync(Cancellation)).IsCancelled);
    }

    [Theory]
    [InlineData(true, false, 5, ReservationResult.ReservationAlreadyCancelled)]
    [InlineData(false, true, 5, ReservationResult.EventCancelled)]
    [InlineData(false, false, -2, ReservationResult.CannotCancelReservation)]
    public async Task Cancel_refuses_a_reservation_in_an_ineligible_state(bool reservationCancelled,
        bool eventCancelled, int startsInDays, ReservationResult expected)
    {
        var original = AddReservation(AddEvent(cancelled: eventCancelled, startsInDays: startsInDays),
            cancelled: reservationCancelled);
        await SaveAsync();

        var outcome = await Service.CancelAsync(original.Id, Reader);

        Assert.Equal(expected, outcome);
        var persisted = await Db.Reservations.AsNoTracking().SingleAsync(Cancellation);
        Assert.Equal(reservationCancelled, persisted.IsCancelled);
        Assert.Equal(original.CancelledOn, persisted.CancelledOn);
    }

    [Fact]
    public async Task Concurrent_bookings_report_a_conflict_and_allow_a_retry_on_the_same_context()
    {
        var entity = AddEvent(capacity: 1);
        await SaveAsync();
        var gate = new ReservationWriteGate("INSERT INTO [Reservations]");
        await using var first = NewContext(gate);
        await using var second = NewContext(gate);
        var firstService = new ReservationService(first);
        var secondService = new ReservationService(second);

        var outcomes = await Task.WhenAll(firstService.ReserveAsync(entity.Id, Reader),
            secondService.ReserveAsync(entity.Id, SecondReader));

        Assert.Single(outcomes, result => result == ReservationResult.Success);
        Assert.Single(outcomes, result => result == ReservationResult.ConcurrencyConflict);
        var winner = await Db.Reservations.AsNoTracking().SingleAsync(Cancellation);
        var firstWon = outcomes[0] == ReservationResult.Success;
        var retryService = firstWon ? secondService : firstService;
        var retryUser = firstWon ? SecondReader : Reader;
        Assert.False(winner.IsCancelled);
        Assert.Equal(ReservationResult.NoAvailableSeats, await retryService.ReserveAsync(entity.Id, retryUser));

        Assert.Equal(ReservationResult.Success, await Service.CancelAsync(winner.Id, winner.UserId));
        Assert.Equal(ReservationResult.Success, await retryService.ReserveAsync(entity.Id, retryUser));
        var active = await Db.Reservations.AsNoTracking().SingleAsync(row => !row.IsCancelled, Cancellation);
        Assert.Equal(retryUser, active.UserId);
    }

    [Fact]
    public async Task Concurrent_cancellations_report_a_conflict_and_leave_one_cancelled_reservation()
    {
        var original = AddReservation(AddEvent());
        await SaveAsync();
        var gate = new ReservationWriteGate("UPDATE [Reservations]");
        await using var first = NewContext(gate);
        await using var second = NewContext(gate);
        var firstService = new ReservationService(first);
        var secondService = new ReservationService(second);

        var outcomes = await Task.WhenAll(firstService.CancelAsync(original.Id, Reader),
            secondService.CancelAsync(original.Id, Reader));

        Assert.Single(outcomes, result => result == ReservationResult.Success);
        Assert.Single(outcomes, result => result == ReservationResult.ConcurrencyConflict);
        var persisted = await Db.Reservations.AsNoTracking().SingleAsync(Cancellation);
        Assert.True(persisted.IsCancelled);
        Assert.NotNull(persisted.CancelledOn);
        var retry = outcomes[0] == ReservationResult.ConcurrencyConflict ? firstService : secondService;
        Assert.Equal(ReservationResult.ReservationAlreadyCancelled, await retry.CancelAsync(original.Id, Reader));
    }

    private sealed class ReservationWriteGate(string statement) : DbCommandInterceptor
    {
        private readonly TaskCompletionSource bothTransactionsReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int writers;

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains(statement, StringComparison.Ordinal))
            {
                if (Interlocked.Increment(ref writers) == 2)
                {
                    bothTransactionsReady.SetResult();
                }

                // Both serializable transactions must finish reading before either tries to write.
                await bothTransactionsReady.Task.WaitAsync(TimeSpan.FromSeconds(20), Cancellation);
            }

            return result;
        }
    }
}
