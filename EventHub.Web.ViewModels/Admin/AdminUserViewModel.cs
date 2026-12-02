
using static EventHub.Common.Constants.RoleConstants;

namespace EventHub.Web.ViewModels.Admin
{
    public class AdminUserViewModel
    {
        public string Id { get; set; }
            = string.Empty;

        public string FirstName { get; set; }
            = string.Empty;

        public string LastName { get; set; }
            = string.Empty;

        public string Email { get; set; }
            = string.Empty;

        public string UserName { get; set; }
            = string.Empty;

        public DateTime RegisteredOn { get; set; }

        public bool EmailConfirmed { get; set; }

        public DateTimeOffset? LockoutEnd { get; set; }

        public int EventsCount { get; set; }

        public int ReservationsCount { get; set; }

        public int ActiveReservationsCount { get; set; }

        public int ReviewsCount { get; set; }

        public int FavoritesCount { get; set; }

        public IEnumerable<string> Roles { get; set; }
            = new List<string>();

        public string FullName =>
            $"{FirstName} {LastName}".Trim();

        public bool IsAdministrator =>
            Roles.Contains(Administrator);

        public bool IsOrganizer =>
            Roles.Contains(Organizer);

        public bool IsLockedOut =>
            LockoutEnd.HasValue &&
            LockoutEnd.Value > DateTimeOffset.UtcNow;

        public bool CanPromoteToOrganizer =>
            !IsAdministrator &&
            !IsOrganizer;

        public bool CanRemoveOrganizerRole =>
            !IsAdministrator &&
            IsOrganizer;

        public string PrimaryRole =>
            IsAdministrator
                ? Administrator
                : IsOrganizer
                    ? Organizer
                    : Roles.Contains(User)
                        ? User
                        : "No role";
    }
}
