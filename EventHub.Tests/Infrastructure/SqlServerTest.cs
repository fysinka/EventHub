using EventHub.Common.Constants;
using EventHub.Data;
using EventHub.Data.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace EventHub.Tests.Infrastructure;

public abstract class SqlServerTest : IAsyncLifetime
{
    protected const string Organizer = "organizer";
    protected const string Reader = "reader";
    protected const string SecondReader = "second-reader";
    protected const string Administrator = "administrator";
    protected const string MissingUser = "missing-user";
    protected const int MissingId = int.MaxValue;
    protected static CancellationToken Cancellation => TestContext.Current.CancellationToken;
    protected DateTime Now { get; } = DateTime.UtcNow;
    protected IServiceProvider Services => scope.ServiceProvider;
    protected ApplicationDbContext Db => Services.GetRequiredService<ApplicationDbContext>();
    protected UserManager<ApplicationUser> Users =>
        Services.GetRequiredService<UserManager<ApplicationUser>>();

    private readonly ServiceProvider provider;
    private readonly AsyncServiceScope scope;
    private readonly string connectionString;
    private bool created;

    protected SqlServerTest()
    {
        var connection = new SqlConnectionStringBuilder
        {
            DataSource = @"(localdb)\MSSQLLocalDB",
            InitialCatalog = $"EventHubTests_{Guid.NewGuid():N}",
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 10
        };
        connectionString = connection.ConnectionString;
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        provider = services.BuildServiceProvider();
        scope = provider.CreateAsyncScope();
    }

    public async ValueTask InitializeAsync()
    {
        created = await Db.Database.EnsureCreatedAsync(Cancellation);
        if (!created)
        {
            throw new InvalidOperationException("The generated test database already exists.");
        }

        Db.Roles.AddRange(NewRole(RoleConstants.User), NewRole(RoleConstants.Organizer),
            NewRole(RoleConstants.Administrator));
        foreach (var id in new[] { Organizer, Reader, SecondReader, Administrator })
        {
            Db.Users.Add(NewUser(id));
            Db.UserRoles.Add(new IdentityUserRole<string> { UserId = id, RoleId = RoleConstants.User });
        }
        Db.UserRoles.Add(new IdentityUserRole<string> { UserId = Organizer, RoleId = RoleConstants.Organizer });
        Db.UserRoles.Add(new IdentityUserRole<string> { UserId = Administrator, RoleId = RoleConstants.Administrator });
        await SaveAsync();
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (created)
            {
                await Db.Database.EnsureDeletedAsync();
            }
        }
        finally
        {
            await scope.DisposeAsync();
            await provider.DisposeAsync();
        }
    }

    protected ApplicationUser NewUser(string id) => new()
    {
        Id = id,
        UserName = $"{id}@eventhub.invalid",
        NormalizedUserName = $"{id.ToUpperInvariant()}@EVENTHUB.INVALID",
        Email = $"{id}@eventhub.invalid",
        NormalizedEmail = $"{id.ToUpperInvariant()}@EVENTHUB.INVALID",
        FirstName = "Test",
        LastName = "User",
        RegisteredOn = Now,
        SecurityStamp = Guid.NewGuid().ToString()
    };

    protected Event AddEvent(string title = "Sample event", bool approved = true, bool cancelled = false,
        int startsInDays = 5, int capacity = 5, string owner = Organizer, int category = 1, int venue = 1)
    {
        var entity = new Event
        {
            Title = title,
            Description = "A description for the sample test event.",
            OrganizerId = owner,
            StartDate = Now.AddDays(startsInDays),
            EndDate = Now.AddDays(startsInDays).AddHours(2),
            CreatedOn = Now,
            Capacity = capacity,
            CategoryId = category,
            VenueId = venue,
            IsApproved = approved,
            IsCancelled = cancelled
        };
        Db.Events.Add(entity);
        return entity;
    }

    protected Reservation AddReservation(Event entity, string user = Reader, bool cancelled = false)
    {
        var reservation = new Reservation
        {
            Event = entity,
            UserId = user,
            ReservedOn = Now.AddDays(-10),
            IsCancelled = cancelled,
            CancelledOn = cancelled ? Now.AddDays(-9) : null
        };
        Db.Reservations.Add(reservation);
        return reservation;
    }

    protected Review AddReview(Event entity, string user = Reader, int rating = 4)
    {
        var review = new Review
        {
            Event = entity,
            UserId = user,
            Rating = rating,
            Comment = "A review from an attendee.",
            CreatedOn = Now
        };
        Db.Reviews.Add(review);
        return review;
    }

    protected async Task SaveAsync()
    {
        await Db.SaveChangesAsync(Cancellation);
        Db.ChangeTracker.Clear();
    }

    protected ApplicationDbContext NewContext(IInterceptor interceptor) => new(
        new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connectionString)
            .AddInterceptors(interceptor).Options);

    private static IdentityRole NewRole(string name) =>
        new(name) { Id = name, NormalizedName = name.ToUpperInvariant() };
}
