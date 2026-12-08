using System.ComponentModel.DataAnnotations;
using EventHub.Web.ViewModels.Event;

namespace EventHub.Tests.Unit;

[Trait("Category", "Unit")]
public class DemoEventImageTests
{
    [Theory]
    [InlineData("https://example.test/event.jpg", true)]
    [InlineData("~/images/events/demo-music.jpg", true)]
    [InlineData("~/images/events/other.jpg", false)]
    [InlineData("/some/local/file.jpg", false)]
    public void Event_form_accepts_only_existing_demo_paths_or_valid_external_urls(string path, bool expected)
    {
        var form = new EventFormViewModel
        {
            Title = "A valid event",
            Description = "A valid event description for the demonstration.",
            StartDate = DateTime.UtcNow.AddDays(1),
            EndDate = DateTime.UtcNow.AddDays(2),
            CategoryId = 1,
            VenueId = 1,
            ImageUrl = path
        };

        Assert.Equal(expected, Validator.TryValidateObject(form, new ValidationContext(form), [], true));
    }
}
