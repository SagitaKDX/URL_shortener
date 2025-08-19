using Microsoft.EntityFrameworkCore;
using shortenerURL_vibing.Data;
using shortenerURL_vibing.Models;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace shortenerURL_vibing.Services
{
    /*
     * ShortUrlService implementation providing URL shortening functionality
     * Handles both anonymous and registered user URL management
     * Implements URL sharing logic - reuses existing URLs instead of creating duplicates
     * Tracks usage count when URLs are regenerated/requested
     * Supports custom aliases and URL normalization
     */
    public class ShortUrlService : IShortUrlService
    {
        private readonly UrlDbContext _context;
        private readonly ILogger<ShortUrlService> _logger;

        public ShortUrlService(UrlDbContext context, ILogger<ShortUrlService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<CreateUrlResult> CreateShortUrlAsync(string originalUrl, Guid? userId = null, string? customAlias = null, string? title = null, string? notes = null)
        {
            try
            {
                if (!await IsValidUrlAsync(originalUrl))
                {
                    throw new ArgumentException("Invalid URL format", nameof(originalUrl));
                }

                var normalizedUrl = await NormalizeUrlAsync(originalUrl);

                // Check if URL already exists
                var existingUrl = await FindExistingUrlAsync(normalizedUrl);
                bool isExisting = existingUrl != null;

                ShortUrl shortUrl;
                if (isExisting)
                {
                    shortUrl = existingUrl!;
                    await IncrementUsageCountAsync(shortUrl.Code);
                    _logger.LogInformation("Reusing existing short URL for {OriginalUrl}: {Code}", originalUrl, shortUrl.Code);
                }
                else
                {
                    // Generate new short URL without checking for existing (we already checked)
                    string code;
                    if (!string.IsNullOrEmpty(customAlias))
                    {
                        if (!await IsCustomAliasAvailableAsync(customAlias))
                        {
                            throw new InvalidOperationException($"Custom alias '{customAlias}' is already taken");
                        }
                        code = customAlias;
                    }
                    else
                    {
                        code = await GenerateUniqueCodeAsync();
                    }

                    shortUrl = new ShortUrl
                    {
                        Code = code,
                        OriginalUrl = originalUrl,
                        NormalizeUrl = normalizedUrl,
                        UsageCount = 1, // First usage
                        IsActive = true
                    };

                    _context.ShortUrls.Add(shortUrl);
                    await _context.SaveChangesAsync();
                    
                    _logger.LogInformation("Created new short URL for {OriginalUrl}: {Code}", originalUrl, shortUrl.Code);
                }

                CreatedUrl? createdUrl = null;
                if (userId.HasValue)
                {
                    // Check if user already saved this URL
                    var existingCreatedUrl = await GetUserCreatedUrlAsync(userId.Value, shortUrl.Id);
                    if (existingCreatedUrl == null)
                    {
                        createdUrl = await SaveUrlForUserAsync(userId.Value, shortUrl.Id, title, notes);
                        _logger.LogInformation("Saved URL to user account: {UserId}, {ShortUrlId}", userId.Value, shortUrl.Id);
                    }
                    else
                    {
                        createdUrl = existingCreatedUrl;
                        _logger.LogInformation("URL already saved to user account: {UserId}, {ShortUrlId}", userId.Value, shortUrl.Id);
                    }
                }

                return new CreateUrlResult
                {
                    ShortUrl = shortUrl,
                    CreatedUrl = createdUrl,
                    IsExisting = isExisting
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating short URL for {OriginalUrl}", originalUrl);
                throw;
            }
        }

        public async Task<ShortUrl> GenerateShortUrlAsync(string originalUrl, string? customAlias = null)
        {
            try
            {
                if (!await IsValidUrlAsync(originalUrl))
                {
                    throw new ArgumentException("Invalid URL format", nameof(originalUrl));
                }

                var normalizedUrl = await NormalizeUrlAsync(originalUrl);

                // Generate code
                string code;
                if (!string.IsNullOrEmpty(customAlias))
                {
                    if (!await IsCustomAliasAvailableAsync(customAlias))
                    {
                        throw new InvalidOperationException($"Custom alias '{customAlias}' is already taken");
                    }
                    code = customAlias;
                }
                else
                {
                    code = await GenerateUniqueCodeAsync();
                }

                var shortUrl = new ShortUrl
                {
                    Code = code,
                    OriginalUrl = originalUrl,
                    NormalizeUrl = normalizedUrl,
                    UsageCount = 1, // First usage
                    IsActive = true
                };

                return shortUrl; // Don't save here, let the caller save it
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating short URL for {OriginalUrl}", originalUrl);
                throw;
            }
        }

        public async Task<ShortUrl?> GetShortUrlByCodeAsync(string code)
        {
            return await _context.ShortUrls
                .FirstOrDefaultAsync(u => u.Code == code && u.IsActive);
        }

        public async Task<string?> GetOriginalUrlAsync(string code)
        {
            var shortUrl = await GetShortUrlByCodeAsync(code);
            return shortUrl?.OriginalUrl;
        }

        public async Task<bool> IncrementUsageCountAsync(string code)
        {
            try
            {
                var shortUrl = await _context.ShortUrls
                    .FirstOrDefaultAsync(u => u.Code == code && u.IsActive);

                if (shortUrl == null)
                {
                    return false;
                }

                shortUrl.UsageCount++;
                await _context.SaveChangesAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error incrementing usage count for code {Code}", code);
                return false;
            }
        }

        public async Task<CreatedUrl> SaveUrlForUserAsync(Guid userId, Guid shortUrlId, string? title = null, string? notes = null)
        {
            try
            {
                // Check if user already saved this URL
                var existingCreatedUrl = await GetUserCreatedUrlAsync(userId, shortUrlId);
                if (existingCreatedUrl != null)
                {
                    // Update existing entry if it was soft deleted
                    if (!existingCreatedUrl.IsActive)
                    {
                        existingCreatedUrl.IsActive = true;
                        existingCreatedUrl.Title = title;
                        existingCreatedUrl.Notes = notes;
                        existingCreatedUrl.CreatedDate = DateTime.UtcNow;
                        await _context.SaveChangesAsync();
                    }
                    return existingCreatedUrl;
                }

                var createdUrl = new CreatedUrl
                {
                    UserId = userId,
                    ShortUrlId = shortUrlId,
                    Title = title,
                    Notes = notes,
                    IsActive = true
                };

                _context.CreatedUrls.Add(createdUrl);
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {UserId} saved short URL {ShortUrlId}", userId, shortUrlId);
                return createdUrl;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving URL for user {UserId}", userId);
                throw;
            }
        }

        public async Task<CreatedUrl?> GetUserCreatedUrlAsync(Guid userId, Guid shortUrlId)
        {
            var result = await _context.CreatedUrls
                .Include(cu => cu.ShortUrl)
                .FirstOrDefaultAsync(cu => cu.UserId == userId && cu.ShortUrlId == shortUrlId);
            _logger.LogInformation("[GetUserCreatedUrlAsync] userId={UserId}, shortUrlId={ShortUrlId}, found={Found}", userId, shortUrlId, result != null);
            return result;
        }

        public async Task<IEnumerable<CreatedUrl>> GetUserCreatedUrlsAsync(Guid userId, bool includeInactive = false)
        {
            _logger.LogInformation("[GetUserCreatedUrlsAsync] userId={UserId}, includeInactive={IncludeInactive}", userId, includeInactive);
            var query = _context.CreatedUrls
                .Include(cu => cu.ShortUrl)
                .Where(cu => cu.UserId == userId);

            if (!includeInactive)
            {
                query = query.Where(cu => cu.IsActive);
            }

            var list = await query
                .OrderByDescending(cu => cu.CreatedDate)
                .ToListAsync();
            _logger.LogInformation("[GetUserCreatedUrlsAsync] userId={UserId}, returned={Count}", userId, list.Count);
            return list;
        }

        public async Task<bool> DeleteUserCreatedUrlAsync(Guid userId, Guid createdUrlId)
        {
            try
            {
                var createdUrl = await _context.CreatedUrls
                    .FirstOrDefaultAsync(cu => cu.Id == createdUrlId && cu.UserId == userId);

                if (createdUrl == null)
                {
                    return false;
                }

                // Soft delete
                createdUrl.IsActive = false;
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {UserId} deleted created URL {CreatedUrlId}", userId, createdUrlId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting created URL {CreatedUrlId} for user {UserId}", createdUrlId, userId);
                return false;
            }
        }

        public async Task<bool> UpdateUserCreatedUrlAsync(Guid userId, Guid createdUrlId, string? title, string? notes)
        {
            try
            {
                var createdUrl = await _context.CreatedUrls
                    .FirstOrDefaultAsync(cu => cu.Id == createdUrlId && cu.UserId == userId && cu.IsActive);

                if (createdUrl == null)
                {
                    return false;
                }

                createdUrl.Title = title;
                createdUrl.Notes = notes;
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {UserId} updated created URL {CreatedUrlId}", userId, createdUrlId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating created URL {CreatedUrlId} for user {UserId}", createdUrlId, userId);
                return false;
            }
        }

        public async Task<ShortUrl?> FindExistingUrlAsync(string originalUrl)
        {
            var normalizedUrl = await NormalizeUrlAsync(originalUrl);
            return await _context.ShortUrls
                .FirstOrDefaultAsync(u => u.NormalizeUrl == normalizedUrl && u.IsActive);
        }

        public async Task<string> NormalizeUrlAsync(string originalUrl)
        {
            try
            {
                // Add protocol if missing
                if (!originalUrl.StartsWith("http://") && !originalUrl.StartsWith("https://"))
                {
                    originalUrl = "https://" + originalUrl;
                }

                var uri = new Uri(originalUrl);
                
                // Normalize: lowercase host, remove trailing slash, remove www prefix, sort query parameters
                var host = uri.Host.ToLowerInvariant();
                if (host.StartsWith("www."))
                {
                    host = host.Substring(4);
                }

                var path = uri.AbsolutePath;
                if (path.EndsWith("/") && path.Length > 1)
                {
                    path = path.TrimEnd('/');
                }

                // Sort query parameters for consistent normalization
                var query = "";
                if (!string.IsNullOrEmpty(uri.Query))
                {
                    var queryParams = uri.Query.TrimStart('?')
                        .Split('&')
                        .Where(p => !string.IsNullOrEmpty(p))
                        .OrderBy(p => p)
                        .ToArray();
                    
                    if (queryParams.Any())
                    {
                        query = "?" + string.Join("&", queryParams);
                    }
                }

                var normalizedUrl = $"{uri.Scheme}://{host}{path}{query}";
                return normalizedUrl;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not normalize URL {OriginalUrl}, using as-is", originalUrl);
                return originalUrl;
            }
        }

        public async Task<int> GetTotalUrlCountAsync()
        {
            return await _context.ShortUrls.CountAsync(u => u.IsActive);
        }

        public async Task<int> GetTotalUsageCountAsync()
        {
            return await _context.ShortUrls
                .Where(u => u.IsActive)
                .SumAsync(u => u.UsageCount);
        }

        public async Task<IEnumerable<ShortUrl>> GetTopUrlsAsync(int count = 10)
        {
            return await _context.ShortUrls
                .Where(u => u.IsActive)
                .OrderByDescending(u => u.UsageCount)
                .Take(count)
                .ToListAsync();
        }

        public async Task<IEnumerable<ShortUrl>> GetRecentUrlsAsync(int count = 10)
        {
            return await _context.ShortUrls
                .Where(u => u.IsActive)
                .OrderByDescending(u => u.Id)
                .Take(count)
                .ToListAsync();
        }

        public async Task<IEnumerable<ShortUrl>> GetRecentRegisteredUserUrlsAsync(int count = 10)
        {
            return await _context.ShortUrls
                .Where(u => u.IsActive)
                .Join(_context.CreatedUrls,
                      shortUrl => shortUrl.Id,
                      createdUrl => createdUrl.ShortUrlId,
                      (shortUrl, createdUrl) => shortUrl)
                .Distinct()
                .OrderByDescending(u => u.Id)
                .Take(count)
                .ToListAsync();
        }

        public async Task<bool> IsCustomAliasAvailableAsync(string alias)
        {
            if (string.IsNullOrWhiteSpace(alias))
            {
                return false;
            }

            // Check if alias contains only allowed characters (alphanumeric, hyphens, underscores)
            if (!Regex.IsMatch(alias, @"^[a-zA-Z0-9_-]+$"))
            {
                return false;
            }

            // Check if alias is not too short or too long
            if (alias.Length < 3 || alias.Length > 50)
            {
                return false;
            }

            // Check if alias is already taken
            return !await _context.ShortUrls.AnyAsync(u => u.Code == alias);
        }

        public async Task<string> GenerateUniqueCodeAsync()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
            const int codeLength = 6;
            
            string code;
            do
            {
                var random = new byte[codeLength];
                using (var rng = RandomNumberGenerator.Create())
                {
                    rng.GetBytes(random);
                }

                var result = new StringBuilder(codeLength);
                foreach (byte b in random)
                {
                    result.Append(chars[b % chars.Length]);
                }
                code = result.ToString();
            }
            while (await _context.ShortUrls.AnyAsync(u => u.Code == code));

            return code;
        }

        public async Task<bool> IsValidUrlAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return false;
            }

            try
            {
                // Add protocol if missing for validation
                if (!url.StartsWith("http://") && !url.StartsWith("https://"))
                {
                    url = "https://" + url;
                }

                var uri = new Uri(url);
                return uri.IsAbsoluteUri && (uri.Scheme == "http" || uri.Scheme == "https");
            }
            catch
            {
                return false;
            }
        }

        public async Task<CreatedUrl?> GetCreatedUrlByIdAsync(Guid id)
        {
            return await _context.CreatedUrls
                .Include(cu => cu.ShortUrl)
                .Include(cu => cu.User)
                .FirstOrDefaultAsync(cu => cu.Id == id && cu.IsActive);
        }

        public async Task<UserUrlsResult> GetUserUrlsAsync(Guid userId, string searchTerm = "", string sortBy = "CreatedDate", string sortDirection = "desc", int page = 1, int pageSize = 10)
        {
            _logger.LogInformation("[GetUserUrlsAsync] userId={UserId}, search='{Search}', sortBy={SortBy}, dir={Dir}, page={Page}, size={Size}", userId, searchTerm, sortBy, sortDirection, page, pageSize);
            var query = _context.CreatedUrls
                .Include(cu => cu.ShortUrl)
                .Where(cu => cu.UserId == userId && cu.IsActive);

            // Apply search filter
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(cu => 
                    cu.ShortUrl.OriginalUrl.Contains(searchTerm) ||
                    cu.ShortUrl.Code.Contains(searchTerm) ||
                    (!string.IsNullOrEmpty(cu.Title) && cu.Title.Contains(searchTerm)) ||
                    (!string.IsNullOrEmpty(cu.Notes) && cu.Notes.Contains(searchTerm)));
            }

            // Apply sorting
            query = sortBy.ToLower() switch
            {
                "createddate" => sortDirection == "asc" ? query.OrderBy(cu => cu.CreatedDate) : query.OrderByDescending(cu => cu.CreatedDate),
                "title" => sortDirection == "asc" ? query.OrderBy(cu => cu.Title) : query.OrderByDescending(cu => cu.Title),
                "usagecount" => sortDirection == "asc" ? query.OrderBy(cu => cu.ShortUrl.UsageCount) : query.OrderByDescending(cu => cu.ShortUrl.UsageCount),
                _ => query.OrderByDescending(cu => cu.CreatedDate)
            };

            var totalCount = await query.CountAsync();

            var createdUrls = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            _logger.LogInformation("[GetUserUrlsAsync] userId={UserId}, pageCount={Returned}/{Total}", userId, createdUrls.Count, totalCount);
            return new UserUrlsResult
            {
                CreatedUrls = createdUrls,
                TotalCount = totalCount
            };
        }

        public async Task<bool> DeleteCreatedUrlAsync(Guid createdUrlId, Guid userId)
        {
            var createdUrl = await _context.CreatedUrls
                .FirstOrDefaultAsync(cu => cu.Id == createdUrlId && cu.UserId == userId && cu.IsActive);

            if (createdUrl == null)
            {
                return false;
            }

            createdUrl.IsActive = false;
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {UserId} deleted created URL {CreatedUrlId}", userId, createdUrlId);
            return true;
        }

        public async Task<bool> UpdateCreatedUrlAsync(Guid createdUrlId, Guid userId, string? title, string? notes)
        {
            var createdUrl = await _context.CreatedUrls
                .FirstOrDefaultAsync(cu => cu.Id == createdUrlId && cu.UserId == userId && cu.IsActive);

            if (createdUrl == null)
            {
                return false;
            }

            createdUrl.Title = title;
            createdUrl.Notes = notes;
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {UserId} updated created URL {CreatedUrlId}", userId, createdUrlId);
            return true;
        }

        public async Task<UrlAnalyticsResult> GetUrlAnalyticsAsync(Guid shortUrlId)
        {
            var shortUrl = await _context.ShortUrls
                .Include(su => su.CreatedUrls.Where(cu => cu.IsActive))
                .ThenInclude(cu => cu.User)
                .FirstOrDefaultAsync(su => su.Id == shortUrlId);

            if (shortUrl == null)
            {
                throw new ArgumentException("Short URL not found", nameof(shortUrlId));
            }

            return new UrlAnalyticsResult
            {
                ShortUrl = shortUrl,
                TotalUsage = shortUrl.UsageCount,
                CreatedDate = shortUrl.CreatedUrls.FirstOrDefault()?.CreatedDate ?? DateTime.UtcNow,
                SavedByUsers = shortUrl.CreatedUrls.ToList()
            };
        }

        public async Task<AdminShortUrlResult> GetShortUrlsForAdminAsync(string searchTerm = "", string sortBy = "UsageCount", string sortDirection = "desc", int page = 1, int pageSize = 15)
        {
            var query = _context.ShortUrls
                .Include(su => su.CreatedUrls.Where(cu => cu.IsActive))
                .ThenInclude(cu => cu.User)
                .AsQueryable();

            // Search functionality
            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(su => su.OriginalUrl.Contains(searchTerm) || 
                                         su.Code.Contains(searchTerm) ||
                                         su.NormalizeUrl.Contains(searchTerm));
            }

            // Apply sorting
            query = sortBy.ToLower() switch
            {
                "originalurl" => sortDirection == "asc" ? query.OrderBy(su => su.OriginalUrl) : query.OrderByDescending(su => su.OriginalUrl),
                "code" => sortDirection == "asc" ? query.OrderBy(su => su.Code) : query.OrderByDescending(su => su.Code),
                "usagecount" => sortDirection == "asc" ? query.OrderBy(su => su.UsageCount) : query.OrderByDescending(su => su.UsageCount),
                "isactive" => sortDirection == "asc" ? query.OrderBy(su => su.IsActive) : query.OrderByDescending(su => su.IsActive),
                _ => query.OrderByDescending(su => su.UsageCount)
            };

            var totalCount = await query.CountAsync();

            var shortUrls = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var results = shortUrls.Select(su => new ShortUrlWithSaveInfo
            {
                ShortUrl = su,
                SavedBy = su.CreatedUrls.ToList(),
                TotalSaves = su.CreatedUrls.Count
            }).ToList();

            return new AdminShortUrlResult
            {
                ShortUrls = results,
                TotalCount = totalCount
            };
        }
    }
}
