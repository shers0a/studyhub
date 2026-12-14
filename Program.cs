using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using proiect_dotnet.Data;
using proiect_dotnet.Filters;
using proiect_dotnet.Models;
using proiect_dotnet.Services;

var builder = WebApplication.CreateBuilder(args);

// PostgreSQL database hosted on Supabase. The connection string contains the database password,
// so it is NOT in appsettings.json or Git: it comes from User Secrets (ConnectionStrings:DefaultConnection).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' was not found. Add it to User Secrets (Supabase connection string).");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// ASP.NET Core Identity with our user class and roles (Admin/User)
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 6;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// A visitor who is not logged in can only read pages (GET); any POST/PUT/DELETE needs a login.
builder.Services.Configure<MvcOptions>(options => options.Filters.Add<RequireLoginForActionsFilter>());

// Check on every request that the login is still valid, so a banned or deleted user is signed out immediately.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);

// Account deletion + moderation (strikes, temporary ban, final deletion)
builder.Services.AddScoped<AccountDeletionService>();
builder.Services.AddScoped<ModerationService>();
builder.Services.AddSingleton<ContentFilter>();

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages(); // the Identity pages (Login/Register) are Razor Pages

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); // must come BEFORE UseAuthorization
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// Create the roles (Admin/User) and the admin account at startup.

using (var scope = app.Services.CreateScope())
{
    // Apply any pending EF Core migrations (creates Follows, StudyGroups, Posts etc. if missing).
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();

    await SeedData.InitializeAsync(scope.ServiceProvider);

    // demo data (users, study groups, posts); runs after SeedData because the users get the User role
    await DemoData.SeedAsync(scope.ServiceProvider);

    // demo follows and reactions (only adds the missing ones, also on an already seeded database)
    await DemoData.SeedFollowsAndReactionsAsync(scope.ServiceProvider);

    // extra demo content (private profile, notifications, ...); only with SeedUsers:DemoContent = true
    await DemoData.SeedExtrasAsync(scope.ServiceProvider);
}

app.Run();
