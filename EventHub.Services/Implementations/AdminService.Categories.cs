
using System.Data;
using System.ComponentModel.DataAnnotations;

using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

using EventHub.Data.Models;
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Services.Implementations
{
    public partial class AdminService
    {
        public async Task<IEnumerable<AdminCategoryViewModel>>
            GetAllCategoriesAsync()
        {
            return await dbContext.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new AdminCategoryViewModel
                {
                    Id = c.Id,
                    Name = c.Name,

                    EventsCount = dbContext.Events
                        .Count(e =>
                            e.CategoryId == c.Id)
                })
                .ToListAsync();
        }

        public async Task<AdminCategoryFormViewModel?>
            GetCategoryForEditAsync(int categoryId)
        {
            return await dbContext.Categories
                .AsNoTracking()
                .Where(c => c.Id == categoryId)
                .Select(c =>
                    new AdminCategoryFormViewModel
                    {
                        Name = c.Name
                    })
                .FirstOrDefaultAsync();
        }

        public async Task<AdminResult> CreateCategoryAsync(
            AdminCategoryFormViewModel model,
            string administratorId)
        {
            if (!await IsAdministratorAsync(
                    administratorId))
            {
                return AdminResult.Unauthorized;
            }

            model.Name = model.Name?.Trim()
                ?? string.Empty;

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

                string normalizedName =
                    model.Name.ToUpperInvariant();

                bool alreadyExists =
                    await dbContext.Categories
                        .AnyAsync(c =>
                            c.Name.ToUpper() ==
                            normalizedName);

                if (alreadyExists)
                {
                    return AdminResult.AlreadyExists;
                }

                Category category = new Category
                {
                    Name = model.Name
                };

                await dbContext.Categories
                    .AddAsync(category);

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

        public async Task<AdminResult> EditCategoryAsync(
            int categoryId,
            AdminCategoryFormViewModel model,
            string administratorId)
        {
            if (!await IsAdministratorAsync(
                    administratorId))
            {
                return AdminResult.Unauthorized;
            }

            model.Name = model.Name?.Trim()
                ?? string.Empty;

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

                Category? category =
                    await dbContext.Categories
                        .FirstOrDefaultAsync(c =>
                            c.Id == categoryId);

                if (category == null)
                {
                    return AdminResult.CategoryNotFound;
                }

                string normalizedName =
                    model.Name.ToUpperInvariant();

                bool alreadyExists =
                    await dbContext.Categories
                        .AnyAsync(c =>
                            c.Id != categoryId &&
                            c.Name.ToUpper() ==
                                normalizedName);

                if (alreadyExists)
                {
                    return AdminResult.AlreadyExists;
                }

                category.Name = model.Name;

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

        public async Task<AdminResult> DeleteCategoryAsync(
            int categoryId,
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

                bool categoryExists =
                    await dbContext.Categories
                        .AnyAsync(c =>
                            c.Id == categoryId);

                if (!categoryExists)
                {
                    return AdminResult.CategoryNotFound;
                }

                bool isInUse = await dbContext.Events
                    .AnyAsync(e =>
                        e.CategoryId == categoryId);

                if (isInUse)
                {
                    return AdminResult.EntityInUse;
                }

                int affectedRows =
                    await dbContext.Categories
                        .Where(c => c.Id == categoryId)
                        .ExecuteDeleteAsync();

                if (affectedRows == 0)
                {
                    return AdminResult.CategoryNotFound;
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

        private static bool IsValidAdminModel(
            object model)
        {
            return Validator.TryValidateObject(
                model,
                new ValidationContext(model),
                new List<ValidationResult>(),
                validateAllProperties: true);
        }
    }
}
