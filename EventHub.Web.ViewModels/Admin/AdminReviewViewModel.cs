
using EventHub.Web.ViewModels.Review;

namespace EventHub.Web.ViewModels.Admin
{
    public class AdminReviewViewModel : ReviewViewModel
    {
        public string UserEmail { get; set; }
            = string.Empty;

        public bool IsEventApproved { get; set; }

        public bool IsEventCancelled { get; set; }

        public int CommentLength =>
            Comment.Length;
    }
}
