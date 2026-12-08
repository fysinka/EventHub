
using System.ComponentModel.DataAnnotations;

using EventHub.Web.ViewModels.Category;

namespace EventHub.Web.ViewModels.Event
{
    public class EventQueryViewModel
    {
        public const int EventsPerPage = 9;

        [StringLength(100, ErrorMessage = "Търсенето трябва да съдържа най-много {1} символа.")]
        public string? SearchTerm { get; set; }

        public int? CategoryId { get; set; }

        public string? City { get; set; }

        public EventSorting Sorting { get; set; }
            = EventSorting.Upcoming;

        [Range(1, int.MaxValue, ErrorMessage = "Номерът на страницата трябва да е положително цяло число.")]
        public int CurrentPage { get; set; } = 1;

        public int TotalEvents { get; set; }

        public int TotalPages =>
            (int)Math.Ceiling(
                (double)TotalEvents / EventsPerPage);

        public IEnumerable<CategoryViewModel> Categories
        {
            get;
            set;
        } = new List<CategoryViewModel>();

        public IEnumerable<string> Cities
        {
            get;
            set;
        } = new List<string>();

        public IEnumerable<EventAllViewModel> Events
        {
            get;
            set;
        } = new List<EventAllViewModel>();
    }
}
