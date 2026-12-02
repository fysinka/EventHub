
using Microsoft.AspNetCore.Identity;
using EventHub.Common.Constants;
using EventHub.Data.Models;

namespace EventHub.Data.Seeding
{
    public static class AdminSeeder
    {
        public static async Task SeedAdminAsync(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext dbContext,
            string email,
            string password)
        {
            var existingAdmin =
                await userManager.FindByEmailAsync(email);

            if (existingAdmin != null)
            {
                if (!await userManager.IsInRoleAsync(
                    existingAdmin, RoleConstants.Administrator))
                {
                    throw new InvalidOperationException(
                        "The configured admin email belongs to a non-admin account.");
                }

                return;
            }

            var admin = new ApplicationUser
            {
                FirstName = "System",
                LastName = "Administrator",
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                RegisteredOn = DateTime.UtcNow
            };

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            IdentityResult result =
                await userManager.CreateAsync(admin, password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(", ",
                        result.Errors.Select(e => e.Description)));
            }

            IdentityResult roleResult =
                await userManager.AddToRoleAsync(
                    admin, RoleConstants.Administrator);

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(", ",
                        roleResult.Errors.Select(e => e.Description)));
            }

            await transaction.CommitAsync();
        }
    }
}
