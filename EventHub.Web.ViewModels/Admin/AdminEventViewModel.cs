
using EventHub.Web.ViewModels.Event;

namespace EventHub.Web.ViewModels.Admin
{
    public class AdminEventViewModel : EventAllViewModel
    {
        public string OrganizerId { get; set; }
            = string.Empty;

        public string OrganizerName { get; set; }
            = string.Empty;

        public string OrganizerEmail { get; set; }
            = string.Empty;

        public string VenueAddress { get; set; }
            = string.Empty;

        public bool CanApprove =>
            !IsApproved &&
            !IsCancelled &&
            StartDate > DateTime.UtcNow;

        public bool CanCancel =>
            !IsCancelled &&
            StartDate > DateTime.UtcNow;
    }
}
