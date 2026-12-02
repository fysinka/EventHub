
namespace EventHub.Web.ViewModels.Event
{
    public class EventAllViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string ImageUrl { get; set; } = string.Empty;

        public string CategoryName { get; set; } = string.Empty;

        public string VenueName { get; set; } = string.Empty;

        public string City { get; set; } = string.Empty;

        public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public DateTime CreatedOn { get; set; }

        public int Capacity { get; set; }

        public int ReservedSeats { get; set; }

        public double AverageRating { get; set; }

        public int ReviewCount { get; set; }

        public bool IsFavorite { get; set; }

        public bool IsApproved { get; set; }

        public bool IsCancelled { get; set; }

        public int AvailableSeats =>
            Math.Max(0, Capacity - ReservedSeats);

        public bool IsSoldOut =>
            AvailableSeats == 0;

        public double OccupancyPercentage =>
            Capacity > 0
                ? (double)ReservedSeats / Capacity * 100
                : 0;

        public string Status
        {
            get
            {
                if (IsCancelled)
                {
                    return "Cancelled";
                }

                if (EndDate <= DateTime.UtcNow)
                {
                    return "Ended";
                }

                if (!IsApproved)
                {
                    return "Pending approval";
                }

                if (StartDate <= DateTime.UtcNow)
                {
                    return "In progress";
                }

                return "Published";
            }
        }
    }
}
