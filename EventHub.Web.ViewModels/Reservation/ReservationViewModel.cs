
namespace EventHub.Web.ViewModels.Reservation
{
    public class ReservationViewModel
    {
        public int Id { get; set; }

        public int EventId { get; set; }

        public string EventTitle { get; set; }
            = string.Empty;

        public string ImageUrl { get; set; }
            = string.Empty;

        public string CategoryName { get; set; }
            = string.Empty;

        public string VenueName { get; set; }
            = string.Empty;

        public string VenueAddress { get; set; }
            = string.Empty;

        public string City { get; set; }
            = string.Empty;

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public DateTime ReservedOn { get; set; }

        public DateTime? CancelledOn { get; set; }

        public bool IsCancelled { get; set; }

        public bool IsEventCancelled { get; set; }

        public bool IsEventApproved { get; set; }

        public bool CanCancel =>
            !IsCancelled &&
            !IsEventCancelled &&
            StartDate > DateTime.UtcNow;

        public string Status
        {
            get
            {
                if (IsEventCancelled)
                {
                    return "Event cancelled";
                }

                if (IsCancelled)
                {
                    return "Cancelled";
                }

                if (EndDate <= DateTime.UtcNow)
                {
                    return "Completed";
                }

                if (StartDate <= DateTime.UtcNow)
                {
                    return "In progress";
                }

                return "Active";
            }
        }
    }
}
