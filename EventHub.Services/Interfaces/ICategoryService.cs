
using EventHub.Web.ViewModels.Category;

namespace EventHub.Services.Interfaces
{
    public interface ICategoryService
    {
        Task<IEnumerable<CategoryViewModel>> GetAllAsync();

        Task<bool> ExistsAsync(int id);
    }
}
