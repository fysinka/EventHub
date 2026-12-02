
using EventHub.Web.ViewModels.Category;

namespace EventHub.Web.ViewModels.Admin
{
    public class AdminCategoryViewModel : CategoryViewModel
    {
        public int EventsCount { get; set; }

        public bool CanDelete =>
            EventsCount == 0;
    }
}
