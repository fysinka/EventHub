
using System.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

using EventHub.Common.Constants;
using EventHub.Data.Models;
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Services.Implementations
{
    public partial class AdminService
    {
        public async Task<IEnumerable<AdminUserViewModel>>
            GetAllUsersAsync()
        {
            return await BuildAdminUserQuery(
                    dbContext.Users.AsNoTracking())
                .ToListAsync();
        }

        public async Task<AdminUserViewModel?>
            GetUserDetailsAsync(string userId)
        {
            return await BuildAdminUserQuery(
                    dbContext.Users
                        .AsNoTracking()
                        .Where(u => u.Id == userId))
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<AdminUserViewModel>>
            GetUsersByRoleAsync(string role)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                return new List<AdminUserViewModel>();
            }

            string normalizedRole =
                role.Trim().ToUpperInvariant();

            IQueryable<ApplicationUser> usersQuery =
                dbContext.Users
                    .AsNoTracking()
                    .Where(u =>
                        dbContext.UserRoles.Any(ur =>
                            ur.UserId == u.Id &&
                            dbContext.Roles.Any(r =>
                                r.Id == ur.RoleId &&
                                r.NormalizedName ==
                                    normalizedRole)));

            return await BuildAdminUserQuery(usersQuery)
                .ToListAsync();
        }

        public async Task<AdminResult>
            PromoteToOrganizerAsync(
                string userId,
                string administratorId)
        {
            if (!await IsAdministratorAsync(
                    administratorId))
            {
                return AdminResult.Unauthorized;
            }

            if (userId == administratorId)
            {
                return AdminResult.CannotModifyOwnAccount;
            }

            if (string.IsNullOrWhiteSpace(userId))
            {
                return AdminResult.UserNotFound;
            }

            try
            {
                await using var transaction =
                    await dbContext.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                ApplicationUser? user =
                    await userManager.FindByIdAsync(userId);

                var eligibility = await CheckOrganizerRoleChangeAsync(user, grant: true);
                if (eligibility != AdminResult.Success)
                {
                    return eligibility;
                }

                var result = await ApplyOrganizerRoleChangeAsync(user!, grant: true);
                if (result != AdminResult.Success)
                {
                    return result;
                }

                await transaction.CommitAsync();

                return AdminResult.Success;
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlEx &&
                    IsConcurrencyError(sqlEx.Number))
            {
                return AdminResult.ConcurrencyConflict;
            }
            catch (SqlException ex)
                when (IsConcurrencyError(ex.Number))
            {
                return AdminResult.ConcurrencyConflict;
            }
        }

        public async Task<AdminResult>
            RemoveOrganizerRoleAsync(
                string userId,
                string administratorId)
        {
            if (!await IsAdministratorAsync(
                    administratorId))
            {
                return AdminResult.Unauthorized;
            }

            if (userId == administratorId)
            {
                return AdminResult.CannotModifyOwnAccount;
            }

            if (string.IsNullOrWhiteSpace(userId))
            {
                return AdminResult.UserNotFound;
            }

            try
            {
                await using var transaction =
                    await dbContext.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                ApplicationUser? user =
                    await userManager.FindByIdAsync(userId);

                var eligibility = await CheckOrganizerRoleChangeAsync(user, grant: false);
                if (eligibility != AdminResult.Success)
                {
                    return eligibility;
                }

                DateTime now = DateTime.UtcNow;

                bool hasUnfinishedEvents =
                    await dbContext.Events
                        .AnyAsync(e =>
                            e.OrganizerId == userId &&
                            !e.IsCancelled &&
                            e.EndDate > now);

                if (hasUnfinishedEvents)
                {
                    return AdminResult
                        .OrganizerHasUpcomingEvents;
                }

                var result = await ApplyOrganizerRoleChangeAsync(user!, grant: false);
                if (result != AdminResult.Success)
                {
                    return result;
                }

                await transaction.CommitAsync();

                return AdminResult.Success;
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqlException sqlEx &&
                    IsConcurrencyError(sqlEx.Number))
            {
                return AdminResult.ConcurrencyConflict;
            }
            catch (SqlException ex)
                when (IsConcurrencyError(ex.Number))
            {
                return AdminResult.ConcurrencyConflict;
            }
        }

        private IQueryable<AdminUserViewModel>
            BuildAdminUserQuery(
                IQueryable<ApplicationUser> query)
        {
            DateTime now = DateTime.UtcNow;

            return query
                .OrderByDescending(u => u.RegisteredOn)
                .ThenBy(u => u.Id)
                .Select(u => new AdminUserViewModel
                {
                    Id = u.Id,

                    FirstName = u.FirstName,
                    LastName = u.LastName,

                    Email = u.Email ?? string.Empty,
                    UserName = u.UserName ?? string.Empty,

                    RegisteredOn = u.RegisteredOn,

                    EmailConfirmed = u.EmailConfirmed,
                    LockoutEnd = u.LockoutEnd,

                    EventsCount = dbContext.Events
                        .Count(e =>
                            e.OrganizerId == u.Id),

                    ReservationsCount =
                        dbContext.Reservations
                            .Count(r =>
                                r.UserId == u.Id),

                    ActiveReservationsCount =
                        dbContext.Reservations
                            .Count(r =>
                                r.UserId == u.Id &&
                                !r.IsCancelled &&
                                !r.Event.IsCancelled &&
                                r.Event.StartDate > now),

                    ReviewsCount = dbContext.Reviews
                        .Count(r =>
                            r.UserId == u.Id),

                    FavoritesCount =
                        dbContext.FavoriteEvents
                            .Count(fe =>
                                fe.UserId == u.Id),

                    Roles = (
                        from userRole in dbContext.UserRoles
                        join role in dbContext.Roles
                            on userRole.RoleId equals role.Id
                        where userRole.UserId == u.Id
                        select role.Name ?? string.Empty
                    ).ToList()
                });
        }

        internal async Task<AdminResult> CheckOrganizerRoleChangeAsync(ApplicationUser? user, bool grant)
        {
            if (user == null)
            {
                return AdminResult.UserNotFound;
            }

            if (await userManager.IsInRoleAsync(user, RoleConstants.Administrator))
            {
                return AdminResult.CannotModifyAdministrator;
            }

            bool isOrganizer = await userManager.IsInRoleAsync(user, RoleConstants.Organizer);
            if (grant && isOrganizer)
            {
                return AdminResult.AlreadyOrganizer;
            }

            if (!grant && !isOrganizer)
            {
                return AdminResult.NotOrganizer;
            }

            return AdminResult.Success;
        }

        // Called within the caller's transaction so a partial role change is rolled back.
        internal async Task<AdminResult> ApplyOrganizerRoleChangeAsync(ApplicationUser user, bool grant)
        {
            if (!await userManager.IsInRoleAsync(user, RoleConstants.User))
            {
                var baseRole = await userManager.AddToRoleAsync(user, RoleConstants.User);
                if (!baseRole.Succeeded)
                {
                    return AdminResult.RoleOperationFailed;
                }
            }

            var change = grant
                ? await userManager.AddToRoleAsync(user, RoleConstants.Organizer)
                : await userManager.RemoveFromRoleAsync(user, RoleConstants.Organizer);
            if (!change.Succeeded)
            {
                return AdminResult.RoleOperationFailed;
            }

            var securityStamp = await userManager.UpdateSecurityStampAsync(user);
            return securityStamp.Succeeded ? AdminResult.Success : AdminResult.RoleOperationFailed;
        }
    }
}
