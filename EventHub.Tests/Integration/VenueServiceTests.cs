using EventHub.Data.Models;
using EventHub.Services.Implementations;
using EventHub.Tests.Infrastructure;

namespace EventHub.Tests.Integration;

[Trait("Category", "Integration")]
public class VenueServiceTests : SqlServerTest
{
    [Fact]
    public async Task Venues_sort_by_city_then_name_and_city_list_is_distinct()
    {
        var first = new Venue { Name = "Alpha venue", Address = "10 Test Street", City = "100 City" };
        var second = new Venue { Name = "Beta venue", Address = "11 Test Street", City = "100 City" };
        var third = new Venue { Name = "Alpha venue", Address = "12 Test Street", City = "200 City" };
        Db.Venues.AddRange(third, second, first);
        await SaveAsync();
        var service = new VenueService(Db);

        var venues = await service.GetAllAsync();
        var cities = await service.GetAllCitiesAsync();

        Assert.Equal(new[] { first.Id, second.Id, third.Id },
            venues.Where(item => item.City is "100 City" or "200 City").Select(item => item.Id));
        Assert.Equal(first.Address, Assert.Single(venues, item => item.Id == first.Id).Address);
        Assert.Equal(new[] { "100 City", "200 City" }, cities.Where(city => city is "100 City" or "200 City"));
        Assert.True(await service.ExistsAsync(third.Id));
        Assert.False(await service.ExistsAsync(MissingId));
    }
}
