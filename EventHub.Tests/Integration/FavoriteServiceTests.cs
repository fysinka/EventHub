using EventHub.Data.Models;
using EventHub.Services.Implementations;
using EventHub.Tests.Infrastructure;
using EventHub.Web.ViewModels.Favorite;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

[Trait("Category", "Integration")]
public class FavoriteServiceTests : SqlServerTest
{
    private FavoriteService Service => new(Db);

    [Fact]
    public async Task Add_persists_a_favorite_for_the_requesting_user_only()
    {
        var entity = AddEvent();
        await SaveAsync();

        Assert.Equal(FavoriteResult.Success, await Service.AddAsync(entity.Id, Reader));

        Assert.True(await Service.IsFavoriteAsync(entity.Id, Reader));
        Assert.False(await Service.IsFavoriteAsync(entity.Id, SecondReader));
        Assert.Equal(entity.Id, Assert.Single(await Service.GetMyFavoritesAsync(Reader)).Id);
    }

    [Fact]
    public async Task Add_does_not_duplicate_a_favorite()
    {
        var entity = AddEvent();
        Db.FavoriteEvents.Add(new FavoriteEvent { Event = entity, UserId = Reader, AddedOn = Now });
        await SaveAsync();

        Assert.Equal(FavoriteResult.AlreadyFavorite, await Service.AddAsync(entity.Id, Reader));

        Assert.Equal(1, await Db.FavoriteEvents.CountAsync(Cancellation));
    }

    [Fact]
    public async Task Remove_affects_only_the_requesting_users_favorite()
    {
        var entity = AddEvent();
        Db.FavoriteEvents.AddRange(
            new FavoriteEvent { Event = entity, UserId = Reader, AddedOn = Now },
            new FavoriteEvent { Event = entity, UserId = SecondReader, AddedOn = Now });
        await SaveAsync();

        Assert.Equal(FavoriteResult.Success, await Service.RemoveAsync(entity.Id, Reader));

        Assert.False(await Service.IsFavoriteAsync(entity.Id, Reader));
        Assert.True(await Service.IsFavoriteAsync(entity.Id, SecondReader));
        Assert.Equal(FavoriteResult.FavoriteNotFound, await Service.RemoveAsync(entity.Id, Reader));
    }

    [Theory]
    [InlineData(true, true, 5, Reader, FavoriteResult.EventCancelled)]
    [InlineData(false, false, 5, Reader, FavoriteResult.EventNotApproved)]
    [InlineData(true, false, -2, Reader, FavoriteResult.EventAlreadyStarted)]
    [InlineData(true, false, 5, MissingUser, FavoriteResult.UserNotFound)]
    public async Task Add_rejects_ineligible_requests(bool approved, bool cancelled, int startsInDays,
        string user, FavoriteResult expected)
    {
        var entity = AddEvent(approved: approved, cancelled: cancelled, startsInDays: startsInDays);
        await SaveAsync();

        Assert.Equal(expected, await Service.AddAsync(entity.Id, user));

        Assert.Empty(await Db.FavoriteEvents.ToListAsync(Cancellation));
    }

    [Fact]
    public async Task Add_rejects_a_missing_event()
    {
        Assert.Equal(FavoriteResult.EventNotFound, await Service.AddAsync(MissingId, Reader));
    }

    [Fact]
    public async Task List_and_count_exclude_unapproved_events_and_other_users()
    {
        var old = AddEvent("Older published event");
        var recent = AddEvent("Recent published event");
        var pending = AddEvent("Pending event", approved: false);
        var other = AddEvent("Another users favorite");
        Db.FavoriteEvents.AddRange(
            new FavoriteEvent { Event = old, UserId = Reader, AddedOn = Now.AddDays(-1) },
            new FavoriteEvent { Event = recent, UserId = Reader, AddedOn = Now },
            new FavoriteEvent { Event = pending, UserId = Reader, AddedOn = Now },
            new FavoriteEvent { Event = other, UserId = SecondReader, AddedOn = Now });
        await SaveAsync();

        var favorites = await Service.GetMyFavoritesAsync(Reader);

        Assert.Equal(new[] { recent.Id, old.Id }, favorites.Select(item => item.Id));
        Assert.Equal(2, await Service.GetCountAsync(Reader));
        Assert.Equal(1, await Service.GetCountAsync(SecondReader));
    }
}
