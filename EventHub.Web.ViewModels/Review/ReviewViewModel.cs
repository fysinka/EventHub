
namespace EventHub.Web.ViewModels.Review
{
    public class ReviewViewModel
    {
        public int Id { get; set; }

        public int EventId { get; set; }

        public string EventTitle { get; set; }
            = string.Empty;

        public string UserId { get; set; }
            = string.Empty;

        public string UserName { get; set; }
            = string.Empty;

        public int Rating { get; set; }

        public string Comment { get; set; }
            = string.Empty;

        public DateTime CreatedOn { get; set; }

        public DateTime? ModifiedOn { get; set; }

        public bool IsOwner { get; set; }

        public bool IsEdited =>
            ModifiedOn.HasValue;
    }
}
