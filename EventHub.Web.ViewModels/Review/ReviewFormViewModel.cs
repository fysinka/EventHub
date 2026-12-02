
using System.ComponentModel.DataAnnotations;

using static EventHub.Common.Constants
    .EntityValidationConstants.Review;

namespace EventHub.Web.ViewModels.Review
{
    public class ReviewFormViewModel : IValidatableObject
    {
        [Range(
            RatingMinValue,
            RatingMaxValue,
            ErrorMessage = "Please select a rating between 1 and 5.")]
        public int Rating { get; set; }

        [Required]
        [StringLength(
            CommentMaxLength,
            MinimumLength = CommentMinLength,
            ErrorMessage = "The comment must be between {2} and {1} characters.")]
        public string Comment { get; set; }
            = string.Empty;

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(Comment) ||
                Comment.Trim().Length < CommentMinLength)
            {
                yield return new ValidationResult(
                    "Please enter a valid comment.",
                    new[] { nameof(Comment) });
            }
        }
    }
}
