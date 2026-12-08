
using Microsoft.AspNetCore.Diagnostics;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using EventHub.Services.Interfaces;
using EventHub.Web.Models;
using EventHub.Web.ViewModels.Event;
using EventHub.Web.ViewModels.Home;

namespace EventHub.Web.Controllers
{
    public class HomeController : BaseController
    {
        internal const string ErrorPath = "/Home/Error";

        private readonly IEventService eventService;
        private readonly ICategoryService categoryService;
        private readonly IVenueService venueService;

        public HomeController(
            IEventService eventService,
            ICategoryService categoryService,
            IVenueService venueService)
        {
            this.eventService = eventService;
            this.categoryService = categoryService;
            this.venueService = venueService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            EventQueryViewModel query =
                new EventQueryViewModel
                {
                    CurrentPage = 1,
                    Sorting = EventSorting.Upcoming
                };

            EventQueryViewModel events =
                await eventService.GetAllAsync(
                    query,
                    GetUserId());

            var categories =
                (await categoryService.GetAllAsync())
                    .ToList();

            var cities =
                (await venueService.GetAllCitiesAsync())
                    .ToList();

            HomeIndexViewModel model =
                new HomeIndexViewModel
                {
                    TotalUpcomingEvents =
                        events.TotalEvents,

                    TotalCategories =
                        categories.Count,

                    TotalCities =
                        cities.Count,

                    UpcomingEvents =
                        events.Events.Take(6).ToList(),

                    Categories = categories,

                    Cities = cities
                };

            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Privacy()
        {
            return View();
        }

        [Route(ErrorPath)]
        [AllowAnonymous]
        [IgnoreAntiforgeryToken]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error([FromServices] ILogger<HomeController> logger)
        {
            int statusCode = HttpContext.Features.Get<IExceptionHandlerFeature>() is not null
                ? StatusCodes.Status500InternalServerError
                : HttpContext.Features.Get<IStatusCodeReExecuteFeature>() is not null
                    ? Response.StatusCode
                    : StatusCodes.Status404NotFound;

            string? requestId = null;
            if (statusCode == StatusCodes.Status500InternalServerError)
            {
                requestId = HttpContext.TraceIdentifier;
                logger.LogError("Rendering an HTTP 500 response. Request ID {RequestId}", requestId);
            }

            var result = View(new ErrorViewModel(statusCode, requestId));
            result.StatusCode = statusCode;
            return result;
        }
    }
}
