using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Services;

// Philippine English for numbers and dates (₱1,500.00), whatever the computer's settings are
var culture = new CultureInfo("en-PH");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

var builder = WebApplication.CreateBuilder(args);

// 1. Register MVC
builder.Services.AddControllersWithViews();

// 2. Read database connection
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string not found.");

// 3. Register MySQL database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySQL(connectionString));

// 4. Register the services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ISettingService, SettingService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IRoomPlanService, RoomPlanService>();
builder.Services.AddScoped<IRoomService, RoomService>();
builder.Services.AddScoped<IBedService, BedService>();
builder.Services.AddScoped<IMeterReadingService, MeterReadingService>();
builder.Services.AddScoped<IBillingService, BillingService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<ITenantService, TenantService>();
builder.Services.AddScoped<INoticeService, NoticeService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<DbSeeder>();

// 5. Login with a cookie. Each user has one role: Owner, Caretaker, Tenant or Guardian.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

var app = builder.Build();

// 6. Add the sample data the first time (after "dotnet ef database update")
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        var pending = await context.Database.GetPendingMigrationsAsync();

        if (pending.Any())
        {
            logger.LogWarning("The database is not up to date. Run: dotnet ef database update");
        }
        else
        {
            await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync();
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Cannot connect to the MySQL database. Start MySQL in Laragon, then run: dotnet ef database update");
    }
}

// 7. Configure HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// 8. Default route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
