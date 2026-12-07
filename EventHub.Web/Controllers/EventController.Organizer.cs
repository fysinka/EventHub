
using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using EventHub.Common.Constants;
using EventHub.Data.Models;
using EventHub.Web.ViewModels.Event;

namespace EventHub.Web.Controllers
{
    public partial class EventController
    {
        [HttpGet]
        [Authorize(Roles = RoleConstants.Organizer)]
        public async Task<IActionResult> Mine()
        {
            if (!await HasOrganizerRoleAsync())
            {
                return Forbid();
            }

            string userId = GetUserId()!;

            var model =
                await eventService.GetMyEventsAsync(
                    userId);

            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = RoleConstants.Organizer)]
        public async Task<IActionResult> Create()
        {
            if (!await HasOrganizerRoleAsync())
            {
                return Forbid();
            }

            EventFormViewModel model =
                new EventFormViewModel();

            await PopulateEventFormAsync(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleConstants.Organizer)]
        public async Task<IActionResult> Create(
            EventFormViewModel model)
        {
            if (!await HasOrganizerRoleAsync())
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                await PopulateEventFormAsync(model);

                return View(model);
            }

            string userId = GetUserId()!;

            try
            {
                int eventId =
                    await eventService.CreateAsync(
                        model,
                        userId);

                SetSuccessMessage(
                    "Събитието беше създадено успешно.");

                SetWarningMessage(
                    "Вашето събитие очаква административно одобрение.");

                return RedirectToAction(
                    nameof(Details),
                    new { id = eventId });
            }
            catch (ValidationException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Моля, проверете въведената информация за събитието.");
            }
            catch (ArgumentException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Моля, проверете датите и данните за събитието.");
            }
            catch (InvalidOperationException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Събитието не може да бъде създадено. Проверете избраната категория, място и дати.");
            }

            await PopulateEventFormAsync(model);

            return View(model);
        }

        [HttpGet]
        [Authorize(Roles = RoleConstants.Organizer)]
        public async Task<IActionResult> Edit(int id)
        {
            if (!await HasOrganizerRoleAsync())
            {
                return Forbid();
            }

            string userId = GetUserId()!;

            if (!await eventService.ExistsAsync(id))
            {
                return NotFound();
            }

            if (!await eventService.IsOrganizerAsync(
                    id,
                    userId))
            {
                return Forbid();
            }

            EventFormViewModel? model =
                await eventService.GetForEditAsync(
                    id,
                    userId);

            if (model == null)
            {
                SetErrorMessage(
                    "Това събитие не може да бъде редактирано.");

                return RedirectToAction(nameof(Mine));
            }

            await PopulateEventFormAsync(model);

            ViewBag.EventId = id;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleConstants.Organizer)]
        public async Task<IActionResult> Edit(
            int id,
            EventFormViewModel model)
        {
            if (!await HasOrganizerRoleAsync())
            {
                return Forbid();
            }

            string userId = GetUserId()!;

            if (!await eventService.ExistsAsync(id))
            {
                return NotFound();
            }

            if (!await eventService.IsOrganizerAsync(
                    id,
                    userId))
            {
                return Forbid();
            }

            ViewBag.EventId = id;

            if (!ModelState.IsValid)
            {
                await PopulateEventFormAsync(model);

                return View(model);
            }

            try
            {
                bool success =
                    await eventService.EditAsync(
                        id,
                        model,
                        userId);

                if (success)
                {
                    SetSuccessMessage(
                        "Промените по събитието бяха запазени успешно.");

                    SetWarningMessage(
                        "Редактираното събитие очаква повторно административно одобрение.");

                    return RedirectToAction(
                        nameof(Details),
                        new { id });
                }

                ModelState.AddModelError(
                    string.Empty,
                    "Събитието не може да бъде редактирано. Проверете неговия статус, датите и съществуващите резервации.");
            }
            catch (ValidationException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Моля, проверете въведената информация за събитието.");
            }
            catch (ArgumentException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Моля, проверете датите и данните за събитието.");
            }
            catch (InvalidOperationException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Промените не можаха да бъдат запазени.");
            }

            await PopulateEventFormAsync(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = RoleConstants.Organizer)]
        public async Task<IActionResult> Cancel(int id)
        {
            if (!await HasOrganizerRoleAsync())
            {
                return Forbid();
            }

            string userId = GetUserId()!;

            if (!await eventService.ExistsAsync(id))
            {
                return NotFound();
            }

            if (!await eventService.IsOrganizerAsync(
                    id,
                    userId))
            {
                return Forbid();
            }

            bool success =
                await eventService.CancelAsync(
                    id,
                    userId);

            if (!success)
            {
                SetErrorMessage(
                    "Това събитие не може да бъде отменено.");
            }
            else
            {
                SetSuccessMessage(
                    "Събитието и всички негови активни резервации бяха отменени успешно.");
            }

            return RedirectToAction(nameof(Mine));
        }

        private async Task PopulateEventFormAsync(
            EventFormViewModel model)
        {
            model.Categories =
                await categoryService.GetAllAsync();

            model.Venues =
                await venueService.GetAllAsync();
        }

        private async Task<bool> HasOrganizerRoleAsync()
        {
            ApplicationUser? user =
                await userManager.GetUserAsync(User);

            if (user == null)
            {
                return false;
            }

            return await userManager.IsInRoleAsync(
                user,
                RoleConstants.Organizer);
        }
    }
}
