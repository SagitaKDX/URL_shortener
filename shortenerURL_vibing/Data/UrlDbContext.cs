using Microsoft.EntityFrameworkCore;
using shortenerURL_vibing.Models;

namespace shortenerURL_vibing.Data
{
    /*
     * Database context for the URL shortener application
     * Manages User, Role, UserRole, and UrlModel entities
     * Configures entity relationships and constraints
     * Implements many-to-many relationship between Users and Roles
     */
    public class UrlDbContext : DbContext
    {
        public UrlDbContext(DbContextOptions<UrlDbContext> options) : base(options)
        {
        }

        public DbSet<UrlModel> Urls { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<EmailVerificationToken> EmailVerificationTokens { get; set; }
        public DbSet<ShortUrl> ShortUrls { get; set; }
        public DbSet<CreatedUrl> CreatedUrls { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure the User entity
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
                entity.Property(e => e.PasswordHash).IsRequired().HasMaxLength(255);
                entity.Property(e => e.DisplayName).HasMaxLength(100);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(e => e.EmailConfirmed).HasDefaultValue(false);

                // Create unique index on Email
                entity.HasIndex(e => e.Email).IsUnique();
            });

            // Configure the Role entity
            modelBuilder.Entity<Role>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(50);
                entity.Property(e => e.MethodType).HasMaxLength(100);

                // Create unique index on Name
                entity.HasIndex(e => e.Name).IsUnique();
            });

            // Configure the UserRole entity (many-to-many relationship)
            modelBuilder.Entity<UserRole>(entity =>
            {
                // Composite primary key
                entity.HasKey(e => new { e.UserId, e.RoleId });
                
                entity.Property(e => e.MethodType).HasMaxLength(100);

                // Configure relationships
                entity.HasOne(ur => ur.User)
                    .WithMany(u => u.UserRoles)
                    .HasForeignKey(ur => ur.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(ur => ur.Role)
                    .WithMany(r => r.UserRoles)
                    .HasForeignKey(ur => ur.RoleId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure the UrlModel entity
            modelBuilder.Entity<UrlModel>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.OriginalUrl).IsRequired().HasMaxLength(2000);
                entity.Property(e => e.ShortenedUrl).IsRequired().HasMaxLength(100);
                entity.Property(e => e.CustomAlias).HasMaxLength(50);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("GETDATE()");
                entity.Property(e => e.ClickCount).HasDefaultValue(0);
                entity.Property(e => e.IsActive).HasDefaultValue(true);

                // Create unique index on ShortenedUrl
                entity.HasIndex(e => e.ShortenedUrl).IsUnique();
                
                // Create unique index on CustomAlias if not null
                entity.HasIndex(e => e.CustomAlias).IsUnique().HasFilter("[CustomAlias] IS NOT NULL");

                // Configure relationship with User (optional foreign key)
                entity.HasOne(u => u.User)
                    .WithMany(u => u.Urls)
                    .HasForeignKey(u => u.UserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Configure the EmailVerificationToken entity
            modelBuilder.Entity<EmailVerificationToken>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Token).IsRequired().HasMaxLength(255);
                entity.Property(e => e.SentAt).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(e => e.ExpiresAt).IsRequired();
                entity.Property(e => e.Used).HasDefaultValue(false);
                entity.Property(e => e.MethodType).HasMaxLength(100).HasDefaultValue("EmailVerification");

                // Configure relationship with User
                entity.HasOne(evt => evt.User)
                    .WithMany()
                    .HasForeignKey(evt => evt.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Create index on Token for faster lookups
                entity.HasIndex(e => e.Token).IsUnique();
                
                // Create index on UserId and Used for efficient queries
                entity.HasIndex(e => new { e.UserId, e.Used });
            });

            // Configure the ShortUrl entity
            modelBuilder.Entity<ShortUrl>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Code).IsRequired().HasMaxLength(100);
                entity.Property(e => e.OriginalUrl).IsRequired().HasMaxLength(2000);
                entity.Property(e => e.NormalizeUrl).IsRequired().HasMaxLength(2000);
                entity.Property(e => e.UsageCount).HasDefaultValue(0);
                entity.Property(e => e.IsActive).HasDefaultValue(true);

                // Create unique index on Code for faster lookups
                entity.HasIndex(e => e.Code).IsUnique();
                
                // Create index on NormalizeUrl for duplicate detection
                entity.HasIndex(e => e.NormalizeUrl);
                
                // Create index on IsActive for filtering
                entity.HasIndex(e => e.IsActive);
            });

            // Configure the CreatedUrl entity
            modelBuilder.Entity<CreatedUrl>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).HasMaxLength(100);
                entity.Property(e => e.Notes).HasMaxLength(500);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.CreatedDate).HasDefaultValueSql("GETUTCDATE()");

                // Configure relationships
                entity.HasOne(cu => cu.User)
                    .WithMany(u => u.CreatedUrls)
                    .HasForeignKey(cu => cu.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(cu => cu.ShortUrl)
                    .WithMany(su => su.CreatedUrls)
                    .HasForeignKey(cu => cu.ShortUrlId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Create composite unique index to prevent duplicate saves
                entity.HasIndex(e => new { e.UserId, e.ShortUrlId }).IsUnique();
                
                // Create index on UserId for user queries
                entity.HasIndex(e => e.UserId);
                
                // Create index on IsActive for filtering
                entity.HasIndex(e => e.IsActive);
            });

            // Seed default roles
            modelBuilder.Entity<Role>().HasData(
                new Role { Id = Guid.NewGuid(), Name = "Admin", MethodType = "Full Access" },
                new Role { Id = Guid.NewGuid(), Name = "User", MethodType = "Standard Access" },
                new Role { Id = Guid.NewGuid(), Name = "Guest", MethodType = "Read Only" }
            );
        }
    }
}
