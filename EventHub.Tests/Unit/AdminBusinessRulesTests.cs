using EventHub.Common.Constants;
using EventHub.Data;
using EventHub.Data.Models;
using EventHub.Services.Implementations;
using EventHub.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventHub.Tests.Unit;

[Trait("Category", "Unit")]
public sealed class AdminBusinessRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(true, false, false, 1, AdminResult.EventNotFound)]
    [InlineData(false, true, true, 0, AdminResult.EventAlreadyCancelled)]
    [InlineData(false, false, true, 0, AdminResult.EventAlreadyStarted)]
    [InlineData(false, false, false, -1, AdminResult.EventAlreadyStarted)]
    [InlineData(false, false, true, 1, AdminResult.EventAlreadyApproved)]
    [InlineData(false, false, false, 1, AdminResult.Success)]
    public void Approval_changes_only_a_future_non_cancelled_pending_event(
        bool missing, bool cancelled, bool approved, int startsInMinutes, AdminResult expected)
    {
        var item = missing ? null : new Event
        {
            IsCancelled = cancelled,
            IsApproved = approved,
            StartDate = Now.AddMinutes(startsInMinutes)
        };

        Assert.Equal(expected, AdminService.ApproveEvent(item, Now));

        if (item is not null)
        {
            Assert.Equal(approved || expected == AdminResult.Success, item.IsApproved);
            Assert.Equal(cancelled, item.IsCancelled);
            Assert.Equal(Now.AddMinutes(startsInMinutes), item.StartDate);
        }
    }

    [Theory]
    [InlineData(" ", 0)]
    [InlineData("unknown", 1)]
    [InlineData("reader", 1)]
    public async Task Admin_mutations_reject_unauthorized_actors_before_accessing_data(string actor, int callsPerOperation)
    {
        await using var db = CreateContext();
        using var users = new UserManagerStub(db);
        var service = new AdminService(db, users);

        Assert.Equal(AdminResult.Unauthorized, await service.ApproveEventAsync(1, actor));
        Assert.Equal(AdminResult.Unauthorized, await service.CancelEventAsync(1, actor));
        Assert.Equal(AdminResult.Unauthorized, await service.DeleteReviewAsync(1, actor));
        Assert.Equal(AdminResult.Unauthorized, await service.CreateCategoryAsync(new AdminCategoryFormViewModel(), actor));
        Assert.Equal(AdminResult.Unauthorized, await service.EditCategoryAsync(1, new AdminCategoryFormViewModel(), actor));
        Assert.Equal(AdminResult.Unauthorized, await service.DeleteCategoryAsync(1, actor));
        Assert.Equal(AdminResult.Unauthorized, await service.CreateVenueAsync(new AdminVenueFormViewModel(), actor));
        Assert.Equal(AdminResult.Unauthorized, await service.EditVenueAsync(1, new AdminVenueFormViewModel(), actor));
        Assert.Equal(AdminResult.Unauthorized, await service.DeleteVenueAsync(1, actor));
        Assert.Equal(AdminResult.Unauthorized, await service.PromoteToOrganizerAsync("target", actor));
        Assert.Equal(AdminResult.Unauthorized, await service.RemoveOrganizerRoleAsync("target", actor));
        Assert.Equal(11 * callsPerOperation, users.Lookups);
        Assert.Empty(users.Changes);
    }

    [Theory]
    [InlineData("", AdminResult.UserNotFound)]
    [InlineData("admin", AdminResult.CannotModifyOwnAccount)]
    public async Task Admin_cannot_change_own_organizer_role_or_use_a_blank_target(string target, AdminResult expected)
    {
        await using var db = CreateContext();
        using var users = new UserManagerStub(db);
        var service = new AdminService(db, users);

        Assert.Equal(expected, await service.PromoteToOrganizerAsync(target, "admin"));
        Assert.Equal(expected, await service.RemoveOrganizerRoleAsync(target, "admin"));
        Assert.Empty(users.Changes);
    }

    [Fact]
    public async Task Admin_catalog_validates_normalized_names_and_venue_location_before_using_the_database()
    {
        await using var db = CreateContext();
        using var users = new UserManagerStub(db);
        var service = new AdminService(db, users);
        var category = new AdminCategoryFormViewModel { Name = "   " };
        var venue = new AdminVenueFormViewModel { Name = " City Hall ", City = " Sofia ", Address = "   " };

        Assert.Equal(AdminResult.InvalidData, await service.CreateCategoryAsync(category, "admin"));
        Assert.Equal(AdminResult.InvalidData, await service.EditCategoryAsync(1, category, "admin"));
        Assert.Equal(AdminResult.InvalidData, await service.CreateVenueAsync(venue, "admin"));
        Assert.Equal(AdminResult.InvalidData, await service.EditVenueAsync(1, venue, "admin"));
        Assert.Empty(category.Name);
        Assert.Equal("City Hall", venue.Name);
        Assert.Equal("Sofia", venue.City);
        Assert.Empty(venue.Address);
    }

    [Theory]
    [InlineData("Sofia", "1 Central Street", false)]
    [InlineData("Plovdiv", "1 Central Street", true)]
    [InlineData("Sofia", "2 Central Street", true)]
    public void Venue_rename_is_not_a_location_change(string city, string address, bool expected)
    {
        var existing = new Venue { Name = "City Hall", City = "Sofia", Address = "1 Central Street" };
        var update = new AdminVenueFormViewModel { Name = "Central Hall", City = city, Address = address };

        Assert.Equal(expected, AdminService.HasVenueLocationChanged(existing, update));
    }

    [Theory]
    [InlineData(null, true, AdminResult.UserNotFound)]
    [InlineData("admin", false, AdminResult.CannotModifyAdministrator)]
    [InlineData("admin", true, AdminResult.CannotModifyAdministrator)]
    [InlineData("organizer", true, AdminResult.AlreadyOrganizer)]
    [InlineData("reader", false, AdminResult.NotOrganizer)]
    [InlineData("organizer", false, AdminResult.Success)]
    [InlineData("reader", true, AdminResult.Success)]
    public async Task Organizer_role_eligibility_protects_admins_and_checks_existing_membership(
        string? roleHolder, bool grant, AdminResult expected)
    {
        await using var db = CreateContext();
        using var users = new UserManagerStub(db);
        var service = new AdminService(db, users);
        var user = roleHolder is null ? null : new ApplicationUser { Id = roleHolder };

        Assert.Equal(expected, await service.CheckOrganizerRoleChangeAsync(user, grant));
        Assert.Empty(users.Changes);
    }

    [Theory]
    [InlineData("no-base-role", true, null, AdminResult.Success, new[] { "add User", "add Organizer", "stamp" })]
    [InlineData("organizer", false, null, AdminResult.Success, new[] { "remove Organizer", "stamp" })]
    [InlineData("no-base-role", false, "add User", AdminResult.RoleOperationFailed, new[] { "add User" })]
    [InlineData("reader", true, "add Organizer", AdminResult.RoleOperationFailed, new[] { "add Organizer" })]
    [InlineData("organizer", false, "remove Organizer", AdminResult.RoleOperationFailed, new[] { "remove Organizer" })]
    [InlineData("reader", true, "stamp", AdminResult.RoleOperationFailed, new[] { "add Organizer", "stamp" })]
    public async Task Role_changes_preserve_user_access_and_stop_on_identity_failure(
        string id, bool grant, string? failure, AdminResult expected, string[] changeOrder)
    {
        await using var db = CreateContext();
        using var users = new UserManagerStub(db) { Failure = failure };
        var service = new AdminService(db, users);

        var result = await service.ApplyOrganizerRoleChangeAsync(new ApplicationUser { Id = id }, grant);

        Assert.Equal(expected, result);
        Assert.Equal(changeOrder, users.Changes);
    }

    private static ApplicationDbContext CreateContext() => new(new DbContextOptions<ApplicationDbContext>());

    // Only the supported Identity operations used by these scenarios are replaced.
    // The unconfigured context fails immediately if any test path reaches EF.
    private sealed class UserManagerStub(ApplicationDbContext db) : UserManager<ApplicationUser>(
        new UserStore<ApplicationUser, IdentityRole, ApplicationDbContext>(db),
        Microsoft.Extensions.Options.Options.Create(new IdentityOptions()), new PasswordHasher<ApplicationUser>(),
        [], [], new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(),
        null!, NullLogger<UserManager<ApplicationUser>>.Instance)
    {
        public int Lookups { get; private set; }
        public string? Failure { get; init; }
        public List<string> Changes { get; } = [];

        public override Task<ApplicationUser?> FindByIdAsync(string userId)
        {
            Lookups++;
            return Task.FromResult(userId == "unknown" ? null : new ApplicationUser { Id = userId });
        }

        public override Task<bool> IsInRoleAsync(ApplicationUser user, string role) =>
            Task.FromResult(role switch
            {
                RoleConstants.Administrator => user.Id == "admin",
                RoleConstants.Organizer => user.Id == "organizer",
                RoleConstants.User => user.Id is "reader" or "organizer",
                _ => false
            });

        public override Task<IdentityResult> AddToRoleAsync(ApplicationUser user, string role) => Change("add " + role);
        public override Task<IdentityResult> RemoveFromRoleAsync(ApplicationUser user, string role) => Change("remove " + role);
        public override Task<IdentityResult> UpdateSecurityStampAsync(ApplicationUser user) => Change("stamp");

        private Task<IdentityResult> Change(string operation)
        {
            Changes.Add(operation);
            return Task.FromResult(operation == Failure
                ? IdentityResult.Failed(new IdentityError { Code = "TestFailure" })
                : IdentityResult.Success);
        }
    }
}
