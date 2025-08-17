using Microsoft.EntityFrameworkCore;
using shortenerURL_vibing.Data;
using shortenerURL_vibing.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add Session support
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add DbContext
builder.Services.AddDbContext<UrlDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add URL Service
builder.Services.AddScoped<IUrlService, UrlService>();

// Add Short URL Service (new dual URL system)
builder.Services.AddScoped<IShortUrlService, ShortUrlService>();

// Add User Service
builder.Services.AddScoped<IUserService, UserService>();

// Add Email Service
builder.Services.AddScoped<IEmailService, EmailService>();

// Add Background Services
builder.Services.AddHostedService<TokenCleanupService>();

// Add Database Seeder Service
builder.Services.AddScoped<DatabaseSeederService>();

var app = builder.Build();

// Seed database on startup (only in development)
if (app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        try
        {
            await scope.ServiceProvider.SeedDatabaseAsync();
        }
        catch (Exception ex)
        {
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
            logger.LogError(ex, "An error occurred while seeding the database");
        }
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Add route for URL redirection - more specific pattern to avoid conflicts
app.MapControllerRoute(
    name: "urlRedirect",
    pattern: "{shortCode:regex(^[A-Za-z0-9]{{4,10}}$)}",
    defaults: new { controller = "Url", action = "RedirectToUrl" });

app.Run();
