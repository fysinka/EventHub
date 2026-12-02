
namespace EventHub.Web.ViewModels.Admin
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }

        public int TotalOrganizers { get; set; }

        public int TotalEvents { get; set; }

        public int ApprovedEvents { get; set; }

        public int PendingEvents { get; set; }

        public int CancelledEvents { get; set; }

        public int UpcomingEvents { get; set; }

        public int CompletedEvents { get; set; }

        public int TotalReservations { get; set; }

        public int ActiveReservations { get; set; }

        public int CancelledReservations { get; set; }

        public int TotalReviews { get; set; }

        public int TotalCategories { get; set; }

        public int TotalVenues { get; set; }

        public int TotalFavorites { get; set; }

        public double AverageRating { get; set; }

        public double ApprovalPercentage =>
            TotalEvents > 0
                ? (double)ApprovedEvents /
                    TotalEvents * 100
                : 0;

        public double ReservationCancellationPercentage =>
            TotalReservations > 0
                ? (double)CancelledReservations /
                    TotalReservations * 100
                : 0;
    }
}
