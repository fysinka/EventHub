using EventHub.Common.Constants;
using EventHub.Data.Models;
using EventHub.Services.Implementations;
using EventHub.Tests.Infrastructure;
using EventHub.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Trait("Category", "Integration")]
public partial class AdminServiceTests : SqlServerTest
{
    private AdminService Service => new(Db, Users);

    [Fact]
    public async Task Dashboard_counts_published_pending_completed_and_cancelled_records_separately()
    {
        var upcoming = AddEvent();
        var finished = AddEvent(startsInDays: -3);
        AddEvent(approved: false);
        AddEvent(approved: false, startsInDays: -3);
        AddEvent(cancelled: true);
        AddReservation(upcoming);
        AddReservation(upcoming, SecondReader, cancelled: true);
        AddReservation(finished);
        AddReview(finished, rating: 5);
        AddReview(finished, SecondReader, rating: 3);
        Db.FavoriteEvents.Add(new FavoriteEvent { Event = upcoming, UserId = Reader, AddedOn = Now });
        await SaveAsync();

        var dashboard = await Service.GetDashboardAsync();

        Assert.Equal(4, dashboard.TotalUsers);
        Assert.Equal(1, dashboard.TotalOrganizers);
        Assert.Equal(5, dashboard.TotalEvents);
        Assert.Equal(2, dashboard.ApprovedEvents);
        Assert.Equal(1, dashboard.PendingEvents);
        Assert.Equal(1, dashboard.CancelledEvents);
        Assert.Equal(1, dashboard.UpcomingEvents);
        Assert.Equal(1, dashboard.CompletedEvents);
        Assert.Equal(3, dashboard.TotalReservations);
        Assert.Equal(1, dashboard.ActiveReservations);
        Assert.Equal(1, dashboard.CancelledReservations);
        Assert.Equal(2, dashboard.TotalReviews);
        Assert.Equal(4d, dashboard.AverageRating);
        Assert.Equal(await Db.Categories.CountAsync(Cancellation), dashboard.TotalCategories);
        Assert.Equal(await Db.Venues.CountAsync(Cancellation), dashboard.TotalVenues);
        Assert.Equal(1, dashboard.TotalFavorites);
    }

    [Fact]
    public async Task Approve_publishes_pending_events_and_removes_them_from_the_queue()
    {
        var pending = AddEvent(approved: false);
        var past = AddEvent(approved: false, startsInDays: -2);
        var cancelled = AddEvent(approved: false, cancelled: true);
        await SaveAsync();
        Assert.Equal(pending.Id, Assert.Single(await Service.GetPendingEventsAsync()).Id);

        var outcome = await Service.ApproveEventAsync(pending.Id, Administrator);

        Assert.Equal(AdminResult.Success, outcome);
        Assert.Empty(await Service.GetPendingEventsAsync());
        var events = (await Service.GetAllEventsAsync()).ToDictionary(item => item.Id);
        Assert.True(events[pending.Id].IsApproved);
        Assert.False(events[past.Id].IsApproved);
        Assert.True(events[cancelled.Id].IsCancelled);
        Assert.Equal(AdminResult.EventAlreadyApproved, await Service.ApproveEventAsync(pending.Id, Administrator));
    }

    [Theory]
    [InlineData(true, 5, AdminResult.EventAlreadyCancelled)]
    [InlineData(false, -2, AdminResult.EventAlreadyStarted)]
    public async Task Admin_cannot_approve_or_cancel_events_in_a_closed_state(bool cancelled, int startsInDays,
        AdminResult expected)
    {
        var entity = AddEvent(approved: false, cancelled: cancelled, startsInDays: startsInDays);
        await SaveAsync();

        Assert.Equal(expected, await Service.ApproveEventAsync(entity.Id, Administrator));
        Assert.Equal(expected, await Service.CancelEventAsync(entity.Id, Administrator));

        var stored = await Db.Events.AsNoTracking().SingleAsync(Cancellation);
        Assert.False(stored.IsApproved);
        Assert.Equal(cancelled, stored.IsCancelled);
    }

    [Fact]
    public async Task Missing_events_are_reported_for_admin_mutations()
    {
        Assert.Equal(AdminResult.EventNotFound, await Service.ApproveEventAsync(MissingId, Administrator));
        Assert.Equal(AdminResult.EventNotFound, await Service.CancelEventAsync(MissingId, Administrator));
    }

    [Fact]
    public async Task Admin_cancellation_cancels_the_events_active_reservations_only()
    {
        var entity = AddEvent();
        var active = AddReservation(entity);
        var previous = AddReservation(entity, SecondReader, cancelled: true);
        var other = AddReservation(AddEvent());
        await SaveAsync();

        var outcome = await Service.CancelEventAsync(entity.Id, Administrator);

        Assert.Equal(AdminResult.Success, outcome);
        Assert.True((await Db.Events.AsNoTracking().SingleAsync(item => item.Id == entity.Id, Cancellation)).IsCancelled);
        var bookings = await Db.Reservations.AsNoTracking().ToDictionaryAsync(item => item.Id, Cancellation);
        Assert.True(bookings[active.Id].IsCancelled);
        Assert.NotNull(bookings[active.Id].CancelledOn);
        Assert.Equal(previous.CancelledOn, bookings[previous.Id].CancelledOn);
        Assert.False(bookings[other.Id].IsCancelled);
    }

    [Theory]
    [InlineData(Reader)]
    [InlineData(MissingUser)]
    [InlineData(" ")]
    public async Task Admin_mutations_reject_actors_without_the_administrator_role(string actor)
    {
        var entity = AddEvent(approved: false);
        var review = AddReview(entity);
        await SaveAsync();
        var category = new AdminCategoryFormViewModel { Name = "Private category" };
        var venue = NewVenue();

        var results = await TaskResults(actor);
        Assert.All(results, result => Assert.Equal(AdminResult.Unauthorized, result));
        var stored = await Db.Events.AsNoTracking().SingleAsync(Cancellation);
        Assert.False(stored.IsApproved);
        Assert.False(stored.IsCancelled);
        Assert.True(await Db.Reviews.AnyAsync(Cancellation));
        Assert.False(await Db.Categories.AnyAsync(item => item.Name == category.Name, Cancellation));
        Assert.False(await Db.Venues.AnyAsync(item => item.Name == venue.Name, Cancellation));

        async Task<AdminResult[]> TaskResults(string user) =>
        [
            await Service.ApproveEventAsync(entity.Id, user), await Service.CancelEventAsync(entity.Id, user),
            await Service.PromoteToOrganizerAsync(SecondReader, user), await Service.RemoveOrganizerRoleAsync(Organizer, user),
            await Service.DeleteReviewAsync(review.Id, user),
            await Service.CreateCategoryAsync(category, user), await Service.EditCategoryAsync(1, category, user),
            await Service.DeleteCategoryAsync(1, user),
            await Service.CreateVenueAsync(venue, user), await Service.EditVenueAsync(1, venue, user),
            await Service.DeleteVenueAsync(1, user)
        ];
    }

    [Fact]
    public async Task Grant_and_revoke_organizer_role_preserve_the_base_role_and_change_security_stamp()
    {
        const string unassigned = "unassigned";
        var user = NewUser(unassigned);
        Db.Users.Add(user);
        await SaveAsync();

        var promotion = await Service.PromoteToOrganizerAsync(unassigned, Administrator);
        var promoted = Assert.IsType<AdminUserViewModel>(await Service.GetUserDetailsAsync(unassigned));

        Assert.Equal(AdminResult.Success, promotion);
        Assert.Contains(RoleConstants.User, promoted.Roles);
        Assert.Contains(RoleConstants.Organizer, promoted.Roles);
        var promotedStamp = await Db.Users.Where(row => row.Id == unassigned).Select(row => row.SecurityStamp).SingleAsync(Cancellation);
        Assert.NotEqual(user.SecurityStamp, promotedStamp);
        Assert.Equal(AdminResult.AlreadyOrganizer, await Service.PromoteToOrganizerAsync(unassigned, Administrator));

        Assert.Equal(AdminResult.Success, await Service.RemoveOrganizerRoleAsync(unassigned, Administrator));
        var revoked = Assert.IsType<AdminUserViewModel>(await Service.GetUserDetailsAsync(unassigned));
        Assert.Equal(RoleConstants.User, Assert.Single(revoked.Roles));
        Assert.NotEqual(promotedStamp,
            await Db.Users.Where(row => row.Id == unassigned).Select(row => row.SecurityStamp).SingleAsync(Cancellation));
        Assert.Equal(AdminResult.NotOrganizer, await Service.RemoveOrganizerRoleAsync(unassigned, Administrator));
    }

    [Fact]
    public async Task Role_changes_protect_the_acting_admin_and_other_admin_profiles()
    {
        const string otherAdmin = "other-admin";
        Db.Users.Add(NewUser(otherAdmin));
        Db.UserRoles.Add(new IdentityUserRole<string> { UserId = otherAdmin, RoleId = RoleConstants.Administrator });
        await SaveAsync();

        Assert.Equal(AdminResult.CannotModifyOwnAccount, await Service.PromoteToOrganizerAsync(Administrator, Administrator));
        Assert.Equal(AdminResult.CannotModifyOwnAccount, await Service.RemoveOrganizerRoleAsync(Administrator, Administrator));
        Assert.Equal(AdminResult.CannotModifyAdministrator, await Service.PromoteToOrganizerAsync(otherAdmin, Administrator));
        Assert.Equal(AdminResult.CannotModifyAdministrator, await Service.RemoveOrganizerRoleAsync(otherAdmin, Administrator));
        Assert.Equal(RoleConstants.Administrator,
            Assert.Single(Assert.IsType<AdminUserViewModel>(await Service.GetUserDetailsAsync(otherAdmin)).Roles));
    }

    [Fact]
    public async Task An_organizer_of_unfinished_events_cannot_lose_the_role()
    {
        AddEvent(approved: false);
        await SaveAsync();

        var outcome = await Service.RemoveOrganizerRoleAsync(Organizer, Administrator);

        Assert.Equal(AdminResult.OrganizerHasUpcomingEvents, outcome);
        Assert.Equal(Organizer, Assert.Single(await Service.GetUsersByRoleAsync(" organizer ")).Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData(MissingUser)]
    public async Task Admin_role_mutations_report_missing_target_users(string id)
    {
        Assert.Equal(AdminResult.UserNotFound, await Service.PromoteToOrganizerAsync(id, Administrator));
        Assert.Equal(AdminResult.UserNotFound, await Service.RemoveOrganizerRoleAsync(id, Administrator));
        Assert.Null(await Service.GetUserDetailsAsync(id));
    }

    [Fact]
    public async Task User_lists_project_activity_and_filter_by_role()
    {
        var entity = AddEvent();
        AddReservation(entity);
        AddReview(entity);
        await SaveAsync();

        var users = (await Service.GetAllUsersAsync()).ToDictionary(user => user.Id);

        Assert.Equal(4, users.Count);
        Assert.Equal(1, users[Organizer].EventsCount);
        Assert.Equal(1, users[Reader].ActiveReservationsCount);
        Assert.Equal(1, users[Reader].ReviewsCount);
        Assert.Empty(await Service.GetUsersByRoleAsync(" "));
        Assert.Equal(Administrator, Assert.Single(await Service.GetUsersByRoleAsync(" administrator ")).Id);
    }

    [Fact]
    public async Task Moderation_lists_details_and_deletes_the_selected_review()
    {
        var entity = AddEvent(approved: false);
        var review = AddReview(entity);
        var other = AddReview(entity, SecondReader);
        await SaveAsync();

        var result = Assert.IsType<AdminReviewViewModel>(await Service.GetReviewDetailsAsync(review.Id));
        Assert.Equal(entity.Title, result.EventTitle);
        Assert.Equal("reader@eventhub.invalid", result.UserEmail);
        Assert.False(result.IsEventApproved);
        Assert.Equal(2, (await Service.GetAllReviewsAsync()).Count());

        Assert.Equal(AdminResult.Success, await Service.DeleteReviewAsync(review.Id, Administrator));
        Assert.Null(await Service.GetReviewDetailsAsync(review.Id));
        Assert.Equal(other.Id, Assert.Single(await Service.GetAllReviewsAsync()).Id);
        Assert.Equal(AdminResult.ReviewNotFound, await Service.DeleteReviewAsync(review.Id, Administrator));
    }
}
