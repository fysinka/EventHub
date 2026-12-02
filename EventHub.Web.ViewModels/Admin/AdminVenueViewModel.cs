
using EventHub.Web.ViewModels.Venue;

namespace EventHub.Web.ViewModels.Admin
{
    public class AdminVenueViewModel : VenueViewModel
    {
        public int EventsCount { get; set; }

        public bool CanDelete =>
            EventsCount == 0;
    }
}
