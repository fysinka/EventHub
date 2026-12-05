
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

using EventHub.Common.Constants;
using EventHub.Data.Models;
using EventHub.Web.Controllers;

namespace EventHub.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = RoleConstants.Administrator)]
    public abstract class AdminBaseController : BaseController
    {
        private readonly UserManager<ApplicationUser>
            adminUserManager;

        protected AdminBaseController(
            UserManager<ApplicationUser> userManager)
        {
            this.adminUserManager = userManager;
        }

        public override async Task OnActionExecutionAsync(
            ActionExecutingContext context,
            ActionExecutionDelegate next)
        {
            ApplicationUser? user =
                await adminUserManager.GetUserAsync(User);

            if (user == null ||
                !await adminUserManager.IsInRoleAsync(
                    user,
                    RoleConstants.Administrator))
            {
                context.Result = Forbid();

                return;
            }

            await next();
        }
    }
}
