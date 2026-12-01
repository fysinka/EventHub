
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

using static EventHub.Common.Constants.EntityValidationConstants.Review;

namespace EventHub.Data.Models
{
    public class Review
    {
        [Key]
        public int Id { get; set; }

        [Range(RatingMinValue, RatingMaxValue)]
        public int Rating { get; set; }

        [Required]
        [MaxLength(CommentMaxLength)]
        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedOn { get; set; }
            = DateTime.UtcNow;

        public DateTime? ModifiedOn { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; } = null!;

        public int EventId { get; set; }

        [ForeignKey(nameof(EventId))]
        public Event Event { get; set; } = null!;
    }
}
