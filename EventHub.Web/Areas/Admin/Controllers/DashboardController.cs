
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using EventHub.Data.Models;
using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Admin;

namespace EventHub.Web.Areas.Admin.Controllers
{
    public class DashboardController : AdminBaseController
    {
        private readonly IAdminService adminService;

        public DashboardController(
            IAdminService adminService,
            UserManager<ApplicationUser> userManager)
            : base(userManager)
        {
            this.adminService = adminService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            AdminDashboardViewModel model =
                await adminService.GetDashboardAsync();

            return View(model);
        }
    }
}
