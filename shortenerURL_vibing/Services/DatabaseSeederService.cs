using Microsoft.EntityFrameworkCore;
using shortenerURL_vibing.Data;
using shortenerURL_vibing.Models;
using shortenerURL_vibing.Services;

namespace shortenerURL_vibing.Services
{
    /*
     * DatabaseSeederService handles initial database setup and seeding
     * Creates default roles (Admin, User) and an initial admin account
     * Ensures proper role assignments and system initialization
     * Runs automatically on application startup for development environment
     */
    public class DatabaseSeederService
    {
        private readonly UrlDbContext _context;
        private readonly IUserService _userService;
        private readonly ILogger<DatabaseSeederService> _logger;

        public DatabaseSeederService(UrlDbContext context, IUserService userService, ILogger<DatabaseSeederService> logger)
        {
            _context = context;
            _userService = userService;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            try
            {
                // Ensure database is created
                await _context.Database.EnsureCreatedAsync();

                // Seed roles
                await SeedRolesAsync();

                // Seed admin user
                await SeedAdminUserAsync();

                _logger.LogInformation("Database seeding completed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during database seeding");
                throw;
            }
        }

        private async Task SeedRolesAsync()
        {
            // Check if roles already exist
            if (await _context.Roles.AnyAsync())
            {
                _logger.LogInformation("Roles already exist, skipping role seeding");
                return;
            }

            var roles = new List<Role>
            {
                new Role
                {
                    Name = "Admin",
                    MethodType = "Administration"
                },
                new Role
                {
                    Name = "User",
                    MethodType = "Standard"
                }
            };

            _context.Roles.AddRange(roles);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Default roles (Admin, User) created successfully");
        }

        private async Task SeedAdminUserAsync()
        {
            // Check if admin user already exists
            var adminRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Admin");
            if (adminRole == null)
            {
                _logger.LogWarning("Admin role not found, cannot create admin user");
                return;
            }

            // Check if admin user already exists by email
            var adminEmail = "admin@urlshortener.local";
            var existingAdminUser = await _userService.GetUserByEmailAsync(adminEmail);

            if (existingAdminUser != null)
            {
                _logger.LogInformation("Admin user already exists: {Email}", adminEmail);
                
                // Ensure admin has the admin role
                var hasAdminRole = await _userService.HasRoleAsync(existingAdminUser.Id, "Admin");
                if (!hasAdminRole)
                {
                    await _userService.AssignRoleToUserAsync(existingAdminUser.Id, adminRole.Id);
                    _logger.LogInformation("Assigned Admin role to existing user: {Email}", adminEmail);
                }
                return;
            }
            var adminPassword = "Admin123!"; // Change this in production!

            var adminUser = new User
            {
                Email = adminEmail,
                DisplayName = "System Administrator",
                PasswordHash = await _userService.HashPasswordAsync(adminPassword),
                IsActive = true,
                EmailConfirmed = true // Admin email is pre-confirmed
            };

            try
            {
                var createdUser = await _userService.CreateUserAsync(adminUser);

                // Assign admin role
                await _userService.AssignRoleToUserAsync(createdUser.Id, adminRole.Id);

                _logger.LogInformation("Default admin user created successfully: {Email}", adminEmail);
                _logger.LogWarning("DEFAULT ADMIN CREDENTIALS - Email: {Email}, Password: {Password} - CHANGE IMMEDIATELY IN PRODUCTION!", adminEmail, adminPassword);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create admin user, but continuing...");
                // Don't throw - the user might already exist
            }
        }
    }

    // Extension method to register the seeder service
    public static class DatabaseSeederExtensions
    {
        public static async Task SeedDatabaseAsync(this IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeederService>();
            await seeder.SeedAsync();
        }
    }
}
