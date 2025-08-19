using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.OAuth.Claims;
using shortenerURL_vibing.Data;
using shortenerURL_vibing.Services;
using System.Web;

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

// Add Google OAuth2 Authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = "Cookies";
    options.DefaultChallengeScheme = "Google";
})
.AddCookie("Cookies", options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
})
.AddGoogle("Google", options =>
{
    options.ClientId = builder.Configuration["Authentication:Google:ClientId"]!;
    options.ClientSecret = builder.Configuration["Authentication:Google:ClientSecret"]!;
    options.CallbackPath = "/signin-google";
    
    // Request email and profile scopes
    options.Scope.Clear();
    options.Scope.Add("openid");
    options.Scope.Add("profile");
    options.Scope.Add("email");
    
    // Save tokens for later use
    options.SaveTokens = true;
    
    // Specify the sign-in scheme
    options.SignInScheme = "Cookies";
    
    // Configure OAuth parameters for better UX
    options.AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
    options.TokenEndpoint = "https://oauth2.googleapis.com/token";
    options.UserInformationEndpoint = "https://www.googleapis.com/oauth2/v2/userinfo";
    
    // Add parameters to improve user experience
    options.Events.OnRedirectToAuthorizationEndpoint = context =>
    {
        var uri = new UriBuilder(context.RedirectUri);
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        
        // Add parameters to improve UX
        query["prompt"] = "select_account"; // Always show account selection
        query["access_type"] = "online"; // We don't need offline access
        
        uri.Query = query.ToString();
        context.Response.Redirect(uri.ToString());
        return Task.CompletedTask;
    };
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
app.UseAuthentication(); // Add authentication middleware
app.UseAuthorization();

// Add route for URL redirection - place BEFORE default and allow custom alias rules
app.MapControllerRoute(
    name: "urlRedirect",
    pattern: "{shortCode:regex(^[A-Za-z0-9_-]{{3,50}}$)}",
    defaults: new { controller = "ShortUrl", action = "RedirectToUrl" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
