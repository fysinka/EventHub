using EventHub.Web.Infrastructure.Email;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using EventHub.Data.Seeding;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EventHub.Data;
using EventHub.Data.Models;
using EventHub.Services.Interfaces;
using EventHub.Services.Implementations;
using System.Globalization;
using Microsoft.AspNetCore.Localization;
using EventHub.Web.Infrastructure;
using EventHub.Web.Controllers;
using Microsoft.AspNetCore.Diagnostics;

namespace EventHub.Web;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        var bulgarianCulture = new CultureInfo("bg-BG");

        CultureInfo.DefaultThreadCurrentCulture = bulgarianCulture;
        CultureInfo.DefaultThreadCurrentUICulture = bulgarianCulture;

        builder.Services.Configure<RequestLocalizationOptions>(options =>
        {
            options.DefaultRequestCulture = new RequestCulture("bg-BG");

            options.SupportedCultures = new List<CultureInfo>
    {
        bulgarianCulture
    };

            options.SupportedUICultures = new List<CultureInfo>
    {
        bulgarianCulture
    };
        });

        var connectionString = builder.Configuration
            .GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' not found.");

        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
                sqlOptions.MigrationsAssembly("EventHub.Web")));

        builder.Services.AddDatabaseDeveloperPageExceptionFilter();

        builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
        {
            options.SignIn.RequireConfirmedAccount = false;

            options.User.RequireUniqueEmail = true;

            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;

            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan =
                TimeSpan.FromMinutes(5);
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddErrorDescriber<BulgarianIdentityErrorDescriber>();

        builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("Email"));
        builder.Services.PostConfigure<EmailSettings>(settings =>
        {
            settings.ApiKey = Environment.GetEnvironmentVariable("Resend__ApiKey");
            if (string.IsNullOrWhiteSpace(settings.ApiKey) && builder.Environment.IsDevelopment())
            {
                settings.ApiKey = new ConfigurationBuilder().AddUserSecrets<Program>(optional: true)
                    .Build()["Resend:ApiKey"];
            }
        });
        builder.Services.AddSingleton<EmailSubmissionLimit>();
        builder.Services.AddSingleton<IdentityEmailQueue>();
        builder.Services.AddHostedService(services => services.GetRequiredService<IdentityEmailQueue>());
        builder.Services.AddHttpClient<ResendEmailSender>(client =>
        {
            client.BaseAddress = new Uri("https://api.resend.com/");
            client.Timeout = TimeSpan.FromSeconds(8);
            client.MaxResponseContentBufferSize = 64 * 1024;
        })
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
        .RemoveAllLoggers();
        builder.Services.AddTransient<IEmailSender<ApplicationUser>>(services =>
            services.GetRequiredService<ResendEmailSender>());

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                await context.HttpContext.Response.WriteAsync(
                    "Твърде много заявки. Опитайте отново след няколко минути.", cancellationToken);
            };
            options.AddPolicy("identity-email", context =>
            {
                if (!HttpMethods.IsPost(context.Request.Method))
                {
                    return RateLimitPartition.GetNoLimiter("read");
                }

                var address = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(address, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 8,
                    Window = TimeSpan.FromMinutes(5),
                    QueueLimit = 0
                });
            });
        });

        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        builder.Services.AddControllersWithViews(options =>
        {
            var messages = options.ModelBindingMessageProvider;
            messages.SetAttemptedValueIsInvalidAccessor((_, field) =>
                $"Въведете валидна стойност за „{field}“.");
            messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_ =>
                "Въведете валидна стойност.");
            messages.SetMissingBindRequiredValueAccessor(_ => "Полето е задължително.");
            messages.SetMissingKeyOrValueAccessor(() => "Въведете стойност.");
            messages.SetMissingRequestBodyRequiredValueAccessor(() => "Заявката трябва да съдържа данни.");
            messages.SetUnknownValueIsInvalidAccessor(field =>
                $"Въведете валидна стойност за „{field}“.");
            messages.SetNonPropertyUnknownValueIsInvalidAccessor(() =>
                "Въведете валидна стойност.");
            messages.SetValueIsInvalidAccessor(_ =>
                "Въведете валидна стойност.");
            messages.SetValueMustNotBeNullAccessor(_ =>
                "Полето е задължително.");
            messages.SetValueMustBeANumberAccessor(field =>
                $"Въведете число за „{field}“.");
            messages.SetNonPropertyValueMustBeANumberAccessor(() =>
                "Въведете число.");
        });
        builder.Services.AddRazorPages();

        builder.Services.AddScoped<ICategoryService, CategoryService>();
        builder.Services.AddScoped<IVenueService, VenueService>();
        builder.Services.AddScoped<IEventService, EventService>();
        builder.Services.AddScoped<IReservationService, ReservationService>();
        builder.Services.AddScoped<IFavoriteService, FavoriteService>();
        builder.Services.AddScoped<IReviewService, ReviewService>();
        builder.Services.AddScoped<IAdminService, AdminService>();

        var app = builder.Build();


        using (var scope = app.Services.CreateScope())
        {
            var services = scope.ServiceProvider;

            var roleManager = services
                .GetRequiredService<RoleManager<IdentityRole>>();

            await RoleSeeder.SeedRolesAsync(roleManager);

            if (app.Environment.IsDevelopment())
            {
                if (app.Configuration.GetValue<bool>("DemoData:Enabled"))
                {
                    var seeder = new DemoDataSeeder(
                        services.GetRequiredService<ApplicationDbContext>(),
                        services.GetRequiredService<UserManager<ApplicationUser>>(),
                        roleManager);

                    if (await seeder.SeedAsync(() => new ConfigurationBuilder()
                            .AddUserSecrets<Program>().Build()["DemoData:Password"]))
                    {
                        app.Logger.LogInformation("The EventHub demonstration data was initialized.");
                    }
                }

                var adminEmail = app.Configuration["AdminAccount:Email"];
                var adminPassword = app.Configuration["AdminAccount:Password"];

                if (!string.IsNullOrWhiteSpace(adminEmail) &&
                    !string.IsNullOrWhiteSpace(adminPassword))
                {
                    var userManager = services
                        .GetRequiredService<UserManager<ApplicationUser>>();

                    var dbContext = services
                        .GetRequiredService<ApplicationDbContext>();

                    await AdminSeeder.SeedAdminAsync(
                        userManager,
                        dbContext,
                        adminEmail,
                        adminPassword);
                }
            }
        }




        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
            app.UseMigrationsEndPoint();
        }
        else
        {
            app.UseExceptionHandler(new ExceptionHandlerOptions
            {
                ExceptionHandlingPath = HomeController.ErrorPath,
                CreateScopeForErrors = true
            });
            app.UseHsts();
        }

        app.UseStatusCodePagesWithReExecute(HomeController.ErrorPath);
        app.UseRequestLocalization();
        app.UseHttpsRedirection();
        app.UseStaticFiles();

        app.UseRouting();

        app.Use(async (context, next) =>
        {
            if (context.Request.Path.Value is { } path &&
                (path.Equals("/Identity/Account/ResetPassword", StringComparison.OrdinalIgnoreCase)
                 || path.Equals("/Identity/Account/ConfirmEmail", StringComparison.OrdinalIgnoreCase)
                 || path.Equals("/Identity/Account/ConfirmEmailChange", StringComparison.OrdinalIgnoreCase)))
            {
                context.Response.Headers["Referrer-Policy"] = "no-referrer";
            }

            await next(context);
        });

        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllerRoute(
            name: "areas",
            pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        app.MapRazorPages();

        await app.RunAsync();
    }
}
