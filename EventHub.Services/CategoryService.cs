
using Microsoft.EntityFrameworkCore;

using EventHub.Data;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Category;

namespace EventHub.Services.Implementations
{
    public class CategoryService : ICategoryService
    {
        private readonly ApplicationDbContext dbContext;

        public CategoryService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<IEnumerable<CategoryViewModel>>
            GetAllAsync()
        {
            return await dbContext.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CategoryViewModel
                {
                    Id = c.Id,
                    Name = c.Name
                })
                .ToListAsync();
        }

        public async Task<bool> ExistsAsync(int id)
        {
            return await dbContext.Categories
                .AnyAsync(c => c.Id == id);
        }
    }
}
