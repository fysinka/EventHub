using EventHub.Data.Models;
using EventHub.Services.Implementations;
using EventHub.Tests.Infrastructure;

namespace EventHub.Tests.Integration;

[Trait("Category", "Integration")]
public class CategoryServiceTests : SqlServerTest
{
    [Fact]
    public async Task Categories_are_sorted_and_project_the_persisted_identifiers()
    {
        var first = new Category { Name = "100 Workshops" };
        var second = new Category { Name = "200 Performances" };
        Db.Categories.AddRange(second, first);
        await SaveAsync();
        var service = new CategoryService(Db);

        var categories = await service.GetAllAsync();

        Assert.Equal(new[] { first.Id, second.Id },
            categories.Where(item => item.Id == first.Id || item.Id == second.Id).Select(item => item.Id));
        Assert.True(await service.ExistsAsync(first.Id));
        Assert.False(await service.ExistsAsync(MissingId));
    }
}
