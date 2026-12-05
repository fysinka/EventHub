
using EventHub.Web.ViewModels.Category;
using EventHub.Web.ViewModels.Event;

namespace EventHub.Web.ViewModels.Home
{
    public class HomeIndexViewModel
    {
        public int TotalUpcomingEvents { get; set; }

        public int TotalCategories { get; set; }

        public int TotalCities { get; set; }

        public IEnumerable<EventAllViewModel>
            UpcomingEvents
        { get; set; }
                = new List<EventAllViewModel>();

        public IEnumerable<CategoryViewModel>
            Categories
        { get; set; }
                = new List<CategoryViewModel>();

        public IEnumerable<string>
            Cities
        { get; set; }
                = new List<string>();
    }
}
