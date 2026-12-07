
using System.ComponentModel.DataAnnotations;

using static EventHub.Common.Constants
    .EntityValidationConstants.Venue;

namespace EventHub.Web.ViewModels.Admin
{
    public class AdminVenueFormViewModel
    {
        [Required(ErrorMessage = "Името на мястото е задължително.")]
        [StringLength(
            NameMaxLength,
            MinimumLength = NameMinLength,
            ErrorMessage = "Името трябва да съдържа между {2} и {1} символа.")]
        [Display(Name = "Име")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Адресът е задължителен.")]
        [StringLength(
            AddressMaxLength,
            MinimumLength = AddressMinLength,
            ErrorMessage = "Адресът трябва да съдържа между {2} и {1} символа.")]
        [Display(Name = "Адрес")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "Градът е задължителен.")]
        [StringLength(
            CityMaxLength,
            MinimumLength = CityMinLength,
            ErrorMessage = "Името на града трябва да съдържа между {2} и {1} символа.")]
        [Display(Name = "Град")]
        public string City { get; set; } = string.Empty;
    }
}
