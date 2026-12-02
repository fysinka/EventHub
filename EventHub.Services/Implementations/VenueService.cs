
using Microsoft.EntityFrameworkCore;

using EventHub.Data;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Venue;

namespace EventHub.Services.Implementations
{
    public class VenueService : IVenueService
    {
        private readonly ApplicationDbContext dbContext;

        public VenueService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<IEnumerable<VenueViewModel>>
            GetAllAsync()
        {
            return await dbContext.Venues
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
        }

        public async Task<bool> ExistsAsync(int id)
        {
            return await dbContext.Venues
                .AnyAsync(v => v.Id == id);
        }

        public async Task<IEnumerable<string>>
            GetAllCitiesAsync()
        {
            return await dbContext.Venues
                .AsNoTracking()
                .Select(v => v.City)
                .Distinct()
                .OrderBy(city => city)
                .ToListAsync();
        }
    }
}
