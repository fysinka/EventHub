using EventHub.Web.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Tests.Integration;

public partial class AdminServiceTests
{
    [Fact]
    public async Task Admin_can_create_edit_and_delete_unused_categories()
    {
        var model = new AdminCategoryFormViewModel { Name = "  Community workshops  " };

        Assert.Equal(AdminResult.Success, await Service.CreateCategoryAsync(model, Administrator));
        var created = Assert.Single(await Service.GetAllCategoriesAsync(), item => item.Name == "Community workshops");
        Assert.Equal(0, created.EventsCount);
        var form = Assert.IsType<AdminCategoryFormViewModel>(await Service.GetCategoryForEditAsync(created.Id));
        form.Name = "  Public workshops  ";

        Assert.Equal(AdminResult.Success, await Service.EditCategoryAsync(created.Id, form, Administrator));
        Assert.Equal("Public workshops", (await Db.Categories.AsNoTracking().SingleAsync(item => item.Id == created.Id, Cancellation)).Name);
        Assert.Equal(AdminResult.Success, await Service.DeleteCategoryAsync(created.Id, Administrator));
        Assert.Null(await Service.GetCategoryForEditAsync(created.Id));
    }

    [Fact]
    public async Task Categories_reject_normalized_duplicates_and_keep_both_original_records()
    {
        var original = await Db.Categories.AsNoTracking().SingleAsync(item => item.Id == 1, Cancellation);
        var another = await Db.Categories.AsNoTracking().SingleAsync(item => item.Id == 2, Cancellation);
        var duplicate = new AdminCategoryFormViewModel { Name = $" {original.Name.ToUpperInvariant()} " };
        var initialCount = await Db.Categories.CountAsync(Cancellation);

        Assert.Equal(AdminResult.AlreadyExists, await Service.CreateCategoryAsync(duplicate, Administrator));
        Assert.Equal(AdminResult.AlreadyExists, await Service.EditCategoryAsync(another.Id, duplicate, Administrator));

        Assert.Equal(initialCount, await Db.Categories.CountAsync(Cancellation));
        Assert.Equal(another.Name, (await Db.Categories.AsNoTracking().SingleAsync(item => item.Id == another.Id, Cancellation)).Name);
    }

    [Fact]
    public async Task Used_categories_cannot_be_deleted()
    {
        var entity = AddEvent();
        await SaveAsync();

        var result = await Service.DeleteCategoryAsync(entity.CategoryId, Administrator);

        Assert.Equal(AdminResult.EntityInUse, result);
        var category = Assert.Single(await Service.GetAllCategoriesAsync(), item => item.Id == entity.CategoryId);
        Assert.Equal(1, category.EventsCount);
        Assert.False(category.CanDelete);
    }

    [Fact]
    public async Task Invalid_category_data_and_missing_category_ids_report_distinct_outcomes()
    {
        var invalid = new AdminCategoryFormViewModel { Name = " " };
        var valid = new AdminCategoryFormViewModel { Name = "Community workshops" };

        Assert.Equal(AdminResult.InvalidData, await Service.CreateCategoryAsync(invalid, Administrator));
        Assert.Equal(AdminResult.InvalidData, await Service.EditCategoryAsync(1, invalid, Administrator));
        Assert.Equal(AdminResult.CategoryNotFound, await Service.EditCategoryAsync(MissingId, valid, Administrator));
        Assert.Equal(AdminResult.CategoryNotFound, await Service.DeleteCategoryAsync(MissingId, Administrator));
    }

    [Fact]
    public async Task Admin_can_create_edit_and_delete_unused_venues()
    {
        var model = NewVenue();
        model.Name = "  Community venue  ";

        Assert.Equal(AdminResult.Success, await Service.CreateVenueAsync(model, Administrator));
        var created = Assert.Single(await Service.GetAllVenuesAsync(), item => item.Name == "Community venue");
        Assert.True(created.CanDelete);
        var form = Assert.IsType<AdminVenueFormViewModel>(await Service.GetVenueForEditAsync(created.Id));
        form.Address = "  22 Test Street  ";
        form.City = "  New city  ";

        Assert.Equal(AdminResult.Success, await Service.EditVenueAsync(created.Id, form, Administrator));
        var updated = Assert.IsType<AdminVenueFormViewModel>(await Service.GetVenueForEditAsync(created.Id));
        Assert.Equal("22 Test Street", updated.Address);
        Assert.Equal("New city", updated.City);
        Assert.Equal(AdminResult.Success, await Service.DeleteVenueAsync(created.Id, Administrator));
        Assert.Null(await Service.GetVenueForEditAsync(created.Id));
    }

    [Fact]
    public async Task Venues_reject_duplicate_name_city_and_address_after_normalization()
    {
        var venue = await Db.Venues.AsNoTracking().SingleAsync(item => item.Id == 1, Cancellation);
        var initialCount = await Db.Venues.CountAsync(Cancellation);
        var duplicate = new AdminVenueFormViewModel
        {
            Name = $" {venue.Name.ToUpperInvariant()} ",
            City = $" {venue.City.ToUpperInvariant()} ",
            Address = $" {venue.Address.ToUpperInvariant()} "
        };

        Assert.Equal(AdminResult.AlreadyExists, await Service.CreateVenueAsync(duplicate, Administrator));
        Assert.Equal(AdminResult.AlreadyExists, await Service.EditVenueAsync(2, duplicate, Administrator));

        Assert.Equal(initialCount, await Db.Venues.CountAsync(Cancellation));
        Assert.False(await Db.Venues.AnyAsync(item => item.Id == 2 && item.Name == venue.Name, Cancellation));
    }

    [Fact]
    public async Task Used_venues_allow_renaming_but_not_relocation_or_deletion()
    {
        var entity = AddEvent();
        await SaveAsync();
        var model = Assert.IsType<AdminVenueFormViewModel>(await Service.GetVenueForEditAsync(entity.VenueId));
        var originalAddress = model.Address;
        model.Name = "Renamed event venue";

        Assert.Equal(AdminResult.Success, await Service.EditVenueAsync(entity.VenueId, model, Administrator));
        model.Address = "88 Changed Street";
        Assert.Equal(AdminResult.EntityInUse, await Service.EditVenueAsync(entity.VenueId, model, Administrator));
        Assert.Equal(AdminResult.EntityInUse, await Service.DeleteVenueAsync(entity.VenueId, Administrator));

        var saved = Assert.Single(await Service.GetAllVenuesAsync(), item => item.Id == entity.VenueId);
        Assert.Equal("Renamed event venue", saved.Name);
        Assert.Equal(originalAddress, saved.Address);
        Assert.Equal(1, saved.EventsCount);
    }

    [Fact]
    public async Task Invalid_venue_data_and_missing_venue_ids_report_distinct_outcomes()
    {
        var invalid = NewVenue();
        invalid.Address = " ";

        Assert.Equal(AdminResult.InvalidData, await Service.CreateVenueAsync(invalid, Administrator));
        Assert.Equal(AdminResult.InvalidData, await Service.EditVenueAsync(1, invalid, Administrator));
        Assert.Equal(AdminResult.VenueNotFound, await Service.EditVenueAsync(MissingId, NewVenue(), Administrator));
        Assert.Equal(AdminResult.VenueNotFound, await Service.DeleteVenueAsync(MissingId, Administrator));
    }

    private static AdminVenueFormViewModel NewVenue() =>
        new() { Name = "Community venue", Address = "10 Test Street", City = "Test city" };
}
