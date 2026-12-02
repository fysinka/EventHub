
using System.ComponentModel.DataAnnotations;

using EventHub.Web.ViewModels.Category;
using EventHub.Web.ViewModels.Venue;

using static EventHub.Common.Constants
    .EntityValidationConstants.Event;

namespace EventHub.Web.ViewModels.Event
{
    public class EventFormViewModel : IValidatableObject
    {
        [Required]
        [StringLength(
            TitleMaxLength,
            MinimumLength = TitleMinLength,
            ErrorMessage = "The title must be between {2} and {1} characters.")]
        [Display(Name = "Event title")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(
            DescriptionMaxLength,
            MinimumLength = DescriptionMinLength,
            ErrorMessage = "The description must be between {2} and {1} characters.")]
        public string Description { get; set; } = string.Empty;

        [StringLength(ImageUrlMaxLength)]
        [Url]
        [Display(Name = "Image URL")]
        public string? ImageUrl { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Start date")]
        public DateTime? StartDate { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "End date")]
        public DateTime? EndDate { get; set; }

        [Range(
            CapacityMinValue,
            CapacityMaxValue,
            ErrorMessage = "Capacity must be between {1} and {2}.")]
        public int Capacity { get; set; } = 100;

        [Range(1, int.MaxValue,
            ErrorMessage = "Please select a category.")]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Please select a venue.")]
        [Display(Name = "Venue")]
        public int VenueId { get; set; }

        public IEnumerable<CategoryViewModel> Categories
        {
            get;
            set;
        } = new List<CategoryViewModel>();

        public IEnumerable<VenueViewModel> Venues
        {
            get;
            set;
        } = new List<VenueViewModel>();

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (Title.Trim().Length < TitleMinLength)
            {
                yield return new ValidationResult(
                    "Please enter a valid event title.",
                    new[] { nameof(Title) });
            }

            if (Description.Trim().Length < DescriptionMinLength)
            {
                yield return new ValidationResult(
                    "Please enter a valid description.",
                    new[] { nameof(Description) });
            }

            if (StartDate.HasValue &&
                EndDate.HasValue &&
                EndDate.Value <= StartDate.Value)
            {
                yield return new ValidationResult(
                    "The end date must be after the start date.",
                    new[] { nameof(EndDate) });
            }

            if (!string.IsNullOrWhiteSpace(ImageUrl))
            {
                if (!Uri.TryCreate(
                        ImageUrl,
                        UriKind.Absolute,
                        out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp &&
                     uri.Scheme != Uri.UriSchemeHttps))
                {
                    yield return new ValidationResult(
                        "Please enter a valid HTTP or HTTPS image URL.",
                        new[] { nameof(ImageUrl) });
                }
            }
        }
    }
}
