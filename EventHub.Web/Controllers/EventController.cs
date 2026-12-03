
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using EventHub.Services.Interfaces;
using EventHub.Web.ViewModels.Event;

namespace EventHub.Web.Controllers
{
    public partial class EventController : BaseController
    {
        private readonly IEventService eventService;
        private readonly ICategoryService categoryService;
        private readonly IVenueService venueService;
        private readonly IReviewService reviewService;

        public EventController(
            IEventService eventService,
            ICategoryService categoryService,
            IVenueService venueService,
            IReviewService reviewService)
        {
            this.eventService = eventService;
            this.categoryService = categoryService;
            this.venueService = venueService;
            this.reviewService = reviewService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> All(
            [FromQuery] EventQueryViewModel query)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            EventQueryViewModel model =
                await eventService.GetAllAsync(
                    query,
                    GetUserId());

            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            string? userId = GetUserId();

            EventDetailsViewModel? model =
                await eventService.GetDetailsAsync(
                    id,
                    userId);

            if (model == null)
            {
                return NotFound();
            }

            ViewBag.Reviews =
                await reviewService.GetEventReviewsAsync(
                    id,
                    userId);

            ViewBag.CanReview =
                userId != null &&
                await reviewService.CanReviewAsync(
                    id,
                    userId);

            return View(model);
        }
    }
}
