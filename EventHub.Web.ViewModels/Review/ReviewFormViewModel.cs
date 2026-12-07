
using System.ComponentModel.DataAnnotations;

using static EventHub.Common.Constants
    .EntityValidationConstants.Review;

namespace EventHub.Web.ViewModels.Review
{
    public class ReviewFormViewModel : IValidatableObject
    {
        [Range(
            1,
            5,
            ErrorMessage = "Оценката трябва да бъде между {1} и {2}.")]
        [Display(Name = "Оценка")]
        public int Rating { get; set; } = 5;

        [Required(ErrorMessage = "Отзивът е задължителен.")]
        [StringLength(
            CommentMaxLength,
            MinimumLength = CommentMinLength,
            ErrorMessage = "Отзивът трябва да съдържа между {2} и {1} символа.")]
        [Display(Name = "Отзив")]
        public string Comment { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(Comment) ||
                Comment.Trim().Length < CommentMinLength)
            {
                yield return new ValidationResult(
                    $"Отзивът трябва да съдържа поне {CommentMinLength} символа.",
                    new[] { nameof(Comment) });
            }
        }
    }
}
