
using System.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

using EventHub.Data.Models;
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Services.Implementations
{
    public partial class AdminService
    {
        public async Task<IEnumerable<AdminVenueViewModel>>
            GetAllVenuesAsync()
        {
            return await dbContext.Venues
                .AsNoTracking()
                .OrderBy(v => v.City)
                .ThenBy(v => v.Name)
                .Select(v => new AdminVenueViewModel
                {
                    Id = v.Id,
                    Name = v.Name,
                    Address = v.Address,
                    City = v.City,

                    EventsCount = dbContext.Events
                        .Count(e =>
                            e.VenueId == v.Id)
                })
                .ToListAsync();
        }

        public async Task<AdminVenueFormViewModel?>
            GetVenueForEditAsync(int venueId)
        {
            return await dbContext.Venues
                .AsNoTracking()
                .Where(v => v.Id == venueId)
                .Select(v =>
                    new AdminVenueFormViewModel
                    {
                        Name = v.Name,
                        Address = v.Address,
                        City = v.City
                    })
                .FirstOrDefaultAsync();
        }

        public async Task<AdminResult> CreateVenueAsync(
            AdminVenueFormViewModel model,
            string administratorId)
        {
            if (!await IsAdministratorAsync(
                    administratorId))
            {
                return AdminResult.Unauthorized;
            }

            NormalizeVenueModel(model);

            if (!IsValidAdminModel(model))
            {
                return AdminResult.InvalidData;
            }

            try
            {
                await using var transaction =
                    await dbContext.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                if (await VenueExistsAsync(model))
                {
                    return AdminResult.AlreadyExists;
                }

                Venue venue = new Venue
                {
                    Name = model.Name,
                    Address = model.Address,
                    City = model.City
                };

                await dbContext.Venues.AddAsync(venue);

                await dbContext.SaveChangesAsync();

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

        public async Task<AdminResult> EditVenueAsync(
            int venueId,
            AdminVenueFormViewModel model,
            string administratorId)
        {
            if (!await IsAdministratorAsync(
                    administratorId))
            {
                return AdminResult.Unauthorized;
            }

            NormalizeVenueModel(model);

            if (!IsValidAdminModel(model))
            {
                return AdminResult.InvalidData;
            }

            try
            {
                await using var transaction =
                    await dbContext.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                Venue? venue = await dbContext.Venues
                    .FirstOrDefaultAsync(v =>
                        v.Id == venueId);

                if (venue == null)
                {
                    return AdminResult.VenueNotFound;
                }

                if (await VenueExistsAsync(
                        model,
                        venueId))
                {
                    return AdminResult.AlreadyExists;
                }

                if (HasVenueLocationChanged(venue, model))
                {
                    bool isInUse =
                        await dbContext.Events
                            .AnyAsync(e =>
                                e.VenueId == venueId);

                    if (isInUse)
                    {
                        return AdminResult.EntityInUse;
                    }
                }

                venue.Name = model.Name;
                venue.Address = model.Address;
                venue.City = model.City;

                await dbContext.SaveChangesAsync();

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

        public async Task<AdminResult> DeleteVenueAsync(
            int venueId,
            string administratorId)
        {
            if (!await IsAdministratorAsync(
                    administratorId))
            {
                return AdminResult.Unauthorized;
            }

            try
            {
                await using var transaction =
                    await dbContext.Database
                        .BeginTransactionAsync(
                            IsolationLevel.Serializable);

                bool venueExists =
                    await dbContext.Venues
                        .AnyAsync(v => v.Id == venueId);

                if (!venueExists)
                {
                    return AdminResult.VenueNotFound;
                }

                bool isInUse = await dbContext.Events
                    .AnyAsync(e => e.VenueId == venueId);

                if (isInUse)
                {
                    return AdminResult.EntityInUse;
                }

                int affectedRows =
                    await dbContext.Venues
                        .Where(v => v.Id == venueId)
                        .ExecuteDeleteAsync();

                if (affectedRows == 0)
                {
                    return AdminResult.VenueNotFound;
                }

                await transaction.CommitAsync();

                return AdminResult.Success;
            }
            catch (SqlException ex)
                when (ex.Number == 547)
            {
                return AdminResult.EntityInUse;
            }
            catch (SqlException ex)
                when (IsConcurrencyError(ex.Number))
            {
                return AdminResult.ConcurrencyConflict;
            }
        }

        private async Task<bool> VenueExistsAsync(
            AdminVenueFormViewModel model,
            int? excludedVenueId = null)
        {
            string name =
                model.Name.ToUpperInvariant();

            string address =
                model.Address.ToUpperInvariant();

            string city =
                model.City.ToUpperInvariant();

            return await dbContext.Venues
                .AnyAsync(v =>
                    (!excludedVenueId.HasValue ||
                        v.Id != excludedVenueId.Value) &&
                    v.Name.ToUpper() == name &&
                    v.Address.ToUpper() == address &&
                    v.City.ToUpper() == city);
        }

        private static void NormalizeVenueModel(
            AdminVenueFormViewModel model)
        {
            model.Name = model.Name?.Trim()
                ?? string.Empty;

            model.Address = model.Address?.Trim()
                ?? string.Empty;

            model.City = model.City?.Trim()
                ?? string.Empty;
        }

        internal static bool HasVenueLocationChanged(Venue venue, AdminVenueFormViewModel model) =>
            venue.Address != model.Address || venue.City != model.City;
    }
}
