
using System.ComponentModel.DataAnnotations;

using static EventHub.Common.Constants
    .EntityValidationConstants.Venue;

namespace EventHub.Web.ViewModels.Admin
{
    public class AdminVenueFormViewModel
    {
        [Required]
        [StringLength(
            NameMaxLength,
            MinimumLength = NameMinLength,
            ErrorMessage = "The name must be between {2} and {1} characters.")]
        [Display(Name = "Venue name")]
        public string Name { get; set; }
            = string.Empty;

        [Required]
        [StringLength(
            AddressMaxLength,
            MinimumLength = AddressMinLength,
            ErrorMessage = "The address must be between {2} and {1} characters.")]
        public string Address { get; set; }
            = string.Empty;

        [Required]
        [StringLength(
            CityMaxLength,
            MinimumLength = CityMinLength,
            ErrorMessage = "The city must be between {2} and {1} characters.")]
        public string City { get; set; }
            = string.Empty;
    }
}
