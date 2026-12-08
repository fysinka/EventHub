using EventHub.Services.Implementations;
using EventHub.Tests.Infrastructure;
using EventHub.Web.ViewModels.Review;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Trait("Category", "Integration")]
public class ReviewServiceTests : SqlServerTest
{
    private ReviewService Service => new(Db);

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public async Task Attendee_can_review_a_completed_event_with_boundary_rating(int rating)
    {
        var entity = AddEvent(startsInDays: -2);
        AddReservation(entity);
        await SaveAsync();
        Assert.True(await Service.CanReviewAsync(entity.Id, Reader));
        var form = new ReviewFormViewModel { Rating = rating, Comment = "  A useful attendee review.  " };

        var outcome = await Service.CreateAsync(entity.Id, Reader, form);

        Assert.Equal(ReviewResult.Success, outcome);
        var review = Assert.Single(await Service.GetMyReviewsAsync(Reader));
        Assert.Equal(entity.Id, review.EventId);
        Assert.Equal(rating, review.Rating);
        Assert.Equal("A useful attendee review.", review.Comment);
        Assert.True(review.IsOwner);
        Assert.False(await Service.CanReviewAsync(entity.Id, Reader));
    }

    [Theory]
    [InlineData(true, false, 5, Reader, false, ReviewResult.EventNotEnded)]
    [InlineData(false, false, -2, Reader, false, ReviewResult.EventNotApproved)]
    [InlineData(true, true, -2, Reader, false, ReviewResult.EventCancelled)]
    [InlineData(true, false, -2, Reader, false, ReviewResult.NoActiveReservation)]
    [InlineData(true, false, -2, Reader, true, ReviewResult.NoActiveReservation)]
    [InlineData(true, false, -2, Organizer, false, ReviewResult.CannotReviewOwnEvent)]
    [InlineData(true, false, -2, MissingUser, false, ReviewResult.UserNotFound)]
    [InlineData(true, false, -2, " ", false, ReviewResult.UserNotFound)]
    public async Task Create_rejects_ineligible_reviewers_and_events(bool approved, bool cancelled, int startsInDays,
        string reviewer, bool cancelledBooking, ReviewResult expected)
    {
        var entity = AddEvent(approved: approved, cancelled: cancelled, startsInDays: startsInDays);
        if (cancelledBooking)
        {
            AddReservation(entity, cancelled: true);
        }
        await SaveAsync();

        var outcome = await Service.CreateAsync(entity.Id, reviewer, ValidReview());

        Assert.Equal(expected, outcome);
        Assert.False(await Service.CanReviewAsync(entity.Id, reviewer));
        Assert.False(await Db.Reviews.AnyAsync(Cancellation));
    }

    [Fact]
    public async Task Create_rejects_a_missing_event()
    {
        Assert.Equal(ReviewResult.EventNotFound, await Service.CreateAsync(MissingId, Reader, ValidReview()));
    }

    [Fact]
    public async Task Create_rejects_a_second_review_by_the_same_attendee()
    {
        var entity = AddEvent(startsInDays: -2);
        AddReservation(entity);
        var original = AddReview(entity);
        await SaveAsync();

        var outcome = await Service.CreateAsync(entity.Id, Reader, ValidReview());

        Assert.Equal(ReviewResult.AlreadyReviewed, outcome);
        Assert.Equal(original.Id, (await Db.Reviews.AsNoTracking().SingleAsync(Cancellation)).Id);
    }

    [Fact]
    public async Task Edit_updates_rating_and_comment_and_sets_modification_date()
    {
        var entity = AddEvent(startsInDays: -2);
        AddReservation(entity);
        var original = AddReview(entity);
        await SaveAsync();
        var form = Assert.IsType<ReviewFormViewModel>(await Service.GetForEditAsync(original.Id, Reader));
        form.Rating = 2;
        form.Comment = "  An updated review from the attendee.  ";

        var outcome = await Service.EditAsync(original.Id, Reader, form);

        Assert.Equal(ReviewResult.Success, outcome);
        var stored = await Db.Reviews.AsNoTracking().SingleAsync(Cancellation);
        Assert.Equal(2, stored.Rating);
        Assert.Equal("An updated review from the attendee.", stored.Comment);
        Assert.NotNull(stored.ModifiedOn);
        Assert.Equal(original.CreatedOn, stored.CreatedOn);
    }

    [Fact]
    public async Task Another_attendee_cannot_load_the_edit_form_or_edit_the_review()
    {
        var entity = AddEvent(startsInDays: -2);
        var original = AddReview(entity);
        await SaveAsync();

        var outcome = await Service.EditAsync(original.Id, SecondReader, ValidReview());

        Assert.Equal(ReviewResult.ReviewNotFound, outcome);
        Assert.Null(await Service.GetForEditAsync(original.Id, SecondReader));
        Assert.Equal(original.Comment, (await Db.Reviews.AsNoTracking().SingleAsync(Cancellation)).Comment);
    }

    [Fact]
    public async Task Edit_rechecks_eligibility_before_saving()
    {
        var entity = AddEvent(startsInDays: -2, cancelled: true);
        var original = AddReview(entity);
        await SaveAsync();

        var outcome = await Service.EditAsync(original.Id, Reader, ValidReview());

        Assert.Equal(ReviewResult.EventCancelled, outcome);
        Assert.Null((await Db.Reviews.AsNoTracking().SingleAsync(Cancellation)).ModifiedOn);
    }

    [Fact]
    public async Task Delete_removes_an_owned_review_but_refuses_a_foreign_one()
    {
        var original = AddReview(AddEvent(startsInDays: -2));
        await SaveAsync();

        Assert.Equal(ReviewResult.ReviewNotFound, await Service.DeleteAsync(original.Id, SecondReader));
        Assert.True(await Db.Reviews.AnyAsync(Cancellation));
        Assert.Equal(ReviewResult.Success, await Service.DeleteAsync(original.Id, Reader));
        Assert.False(await Db.Reviews.AnyAsync(Cancellation));
    }

    [Fact]
    public async Task Listing_marks_ownership_and_hides_public_reviews_for_unapproved_events()
    {
        var published = AddEvent(startsInDays: -3);
        var pending = AddEvent(approved: false, startsInDays: -3);
        var owned = AddReview(published);
        var other = AddReview(published, SecondReader);
        AddReview(pending);
        await SaveAsync();

        var publicReviews = (await Service.GetEventReviewsAsync(published.Id, Reader)).ToDictionary(x => x.Id);

        Assert.True(publicReviews[owned.Id].IsOwner);
        Assert.False(publicReviews[other.Id].IsOwner);
        Assert.Empty(await Service.GetEventReviewsAsync(pending.Id));
        Assert.All(await Service.GetMyReviewsAsync(Reader), review => Assert.Equal(Reader, review.UserId));
    }

    private static ReviewFormViewModel ValidReview() =>
        new() { Rating = 5, Comment = "This was a well organized event." };
}
