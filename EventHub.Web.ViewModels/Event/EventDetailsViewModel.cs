
namespace EventHub.Web.ViewModels.Event
{
    public class EventDetailsViewModel : EventAllViewModel
    {
        public string VenueAddress { get; set; }
            = string.Empty;

        public string OrganizerId { get; set; }
            = string.Empty;

        public string OrganizerName { get; set; }
            = string.Empty;

        public bool IsApproved { get; set; }

        public bool IsCancelled { get; set; }

        public bool HasReservation { get; set; }

        public bool IsOrganizer { get; set; }

        public bool HasEnded =>
            EndDate <= DateTime.UtcNow;

        public bool HasStarted =>
            StartDate <= DateTime.UtcNow;

        public bool CanReserve =>
            IsApproved &&
            !IsCancelled &&
            !HasStarted &&
            !IsSoldOut &&
            !HasReservation &&
            !IsOrganizer;
    }
}
