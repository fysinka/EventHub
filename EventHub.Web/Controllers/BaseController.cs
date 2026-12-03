
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using EventHub.Common.Constants;

namespace EventHub.Web.Controllers
{
    public abstract class BaseController : Controller
    {
        protected string? GetUserId()
        {
            return User.FindFirstValue(
                ClaimTypes.NameIdentifier);
        }

        protected bool IsAuthenticated()
        {
            return User.Identity?.IsAuthenticated
                ?? false;
        }

        protected bool IsAdministrator()
        {
            return User.IsInRole(
                RoleConstants.Administrator);
        }

        protected bool IsOrganizer()
        {
            return User.IsInRole(
                RoleConstants.Organizer);
        }

        protected void SetSuccessMessage(string message)
        {
            TempData["SuccessMessage"] = message;
        }

        protected void SetErrorMessage(string message)
        {
            TempData["ErrorMessage"] = message;
        }

        protected void SetWarningMessage(string message)
        {
            TempData["WarningMessage"] = message;
        }
    }
}
