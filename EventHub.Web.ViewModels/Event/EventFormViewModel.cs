
using System.ComponentModel.DataAnnotations;
using EventHub.Common.Constants;

using EventHub.Web.ViewModels.Category;
using EventHub.Web.ViewModels.Venue;

using static EventHub.Common.Constants
    .EntityValidationConstants.Event;

namespace EventHub.Web.ViewModels.Event
{
    public class EventFormViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Заглавието е задължително.")]
        [StringLength(
            TitleMaxLength,
            MinimumLength = TitleMinLength,
            ErrorMessage = "Заглавието трябва да съдържа между {2} и {1} символа.")]
        [Display(Name = "Заглавие")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Описанието е задължително.")]
        [StringLength(
            DescriptionMaxLength,
            MinimumLength = DescriptionMinLength,
            ErrorMessage = "Описанието трябва да съдържа между {2} и {1} символа.")]
        [Display(Name = "Описание")]
        public string Description { get; set; } = string.Empty;

        [StringLength(
            ImageUrlMaxLength,
            ErrorMessage = "Линкът към изображението е прекалено дълъг.")]
        [Display(Name = "Изображение")]
        public string? ImageUrl { get; set; }

        [Required(ErrorMessage = "Началната дата е задължителна.")]
        [Display(Name = "Начална дата")]
        public DateTime? StartDate { get; set; }

        [Required(ErrorMessage = "Крайната дата е задължителна.")]
        [Display(Name = "Крайна дата")]
        public DateTime? EndDate { get; set; }


        [Range(
            1,
            10000,
            ErrorMessage = "Капацитетът трябва да бъде между {1} и {2} участници.")]
        [Display(Name = "Капацитет")]
        public int Capacity { get; set; } = 100;


        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "Изберете категория.")]
        [Display(Name = "Категория")]
        public int CategoryId { get; set; }

        [Range(
            1,
            int.MaxValue,
            ErrorMessage = "Изберете място за провеждане.")]
        [Display(Name = "Място")]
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
            if (string.IsNullOrWhiteSpace(Title) ||
                Title.Trim().Length < TitleMinLength)
            {
                yield return new ValidationResult(
                    $"Заглавието трябва да съдържа поне {TitleMinLength} символа.",
                    new[] { nameof(Title) });
            }

            if (string.IsNullOrWhiteSpace(Description) ||
                Description.Trim().Length < DescriptionMinLength)
            {
                yield return new ValidationResult(
                    $"Описанието трябва да съдържа поне {DescriptionMinLength} символа.",
                    new[] { nameof(Description) });
            }

            if (StartDate.HasValue &&
                EndDate.HasValue &&
                EndDate.Value <= StartDate.Value)
            {
                yield return new ValidationResult(
                    "Крайната дата трябва да бъде след началната.",
                    new[] { nameof(EndDate) });
            }

            if (!string.IsNullOrWhiteSpace(ImageUrl) && !DemoEventImages.IsLocalPath(ImageUrl.Trim()))
            {
                if (!Uri.TryCreate(
                        ImageUrl.Trim(),
                        UriKind.Absolute,
                        out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp &&
                     uri.Scheme != Uri.UriSchemeHttps) ||
                    string.IsNullOrEmpty(uri.Host) ||
                    !string.IsNullOrEmpty(uri.UserInfo))
                {
                    yield return new ValidationResult(
                        "Въведете валиден HTTP или HTTPS адрес на изображение без потребителско име и парола.",
                        new[] { nameof(ImageUrl) });
                }
            }
        }
    }
}
