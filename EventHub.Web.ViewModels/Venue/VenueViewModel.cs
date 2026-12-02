
namespace EventHub.Web.ViewModels.Venue
{
    public class VenueViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;

        public string City { get; set; } = string.Empty;

        public string DisplayName => $"{Name} - {City}";
    }
}
