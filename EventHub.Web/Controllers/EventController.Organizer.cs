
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
                    "Event created successfully.");

                SetWarningMessage(
                    "Your event is awaiting approval.");

                return RedirectToAction(
                    nameof(Details),
                    new { id = eventId });
            }
            catch (ValidationException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Please check the event information.");
            }
            catch (ArgumentException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Please check the event dates and details.");
            }
            catch (InvalidOperationException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The event could not be created. Check the selected category, venue and dates.");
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
                    "This event cannot be edited.");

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
                        "Event updated successfully.");

                    SetWarningMessage(
                        "The updated event is awaiting approval.");

                    return RedirectToAction(
                        nameof(Details),
                        new { id });
                }

                ModelState.AddModelError(
                    string.Empty,
                    "The event could not be updated. Check its status, dates and existing reservations.");
            }
            catch (ValidationException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Please check the event information.");
            }
            catch (ArgumentException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Please check the event dates and details.");
            }
            catch (InvalidOperationException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The requested changes could not be saved.");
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
                    "This event could not be cancelled.");
            }
            else
            {
                SetSuccessMessage(
                    "Event cancelled successfully.");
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
