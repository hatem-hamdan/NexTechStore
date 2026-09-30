using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;
using NexTechStoreDataAccess.Context;
using NexTechStoreDataAccess.Entities;

namespace NexTechStoreBusiness.Services;

public class BannerService : IBannerService
{
    private readonly NexTechStoreDbContext _context;
    private readonly ILogger<BannerService> _logger;

    public BannerService(NexTechStoreDbContext context, ILogger<BannerService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<HomeBannerDto?> GetActiveHomeBannerAsync()
    {
        return await _context.HomeBanners
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Id)
            .Select(x => new HomeBannerDto
            {
                Id = x.Id,
                IsActive = x.IsActive,
                Badge = x.Badge,
                Title = x.Title,
                Description = x.Description,
                ButtonText = x.ButtonText,
                ButtonLink = x.ButtonLink,
                BackgroundType = x.BackgroundType,
                BackgroundColor = x.BackgroundColor,
                GradientColor1 = x.GradientColor1,
                GradientColor2 = x.GradientColor2,
                BackgroundImageUrl = x.BackgroundImageUrl,
                TitleColor = x.TitleColor,
                TextColor = x.TextColor,
                ButtonColor = x.ButtonColor
            })
            .FirstOrDefaultAsync();
    }

    public async Task<FeaturedBannerDto?> GetActiveFeaturedBannerAsync()
    {
        return await _context.FeaturedBanners
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Id)
            .Select(x => new FeaturedBannerDto
            {
                Id = x.Id,
                IsActive = x.IsActive,
                Badge = x.Badge,
                Title = x.Title,
                Description = x.Description,
                ProductId = x.ProductId,
                ProductName = x.Product != null ? x.Product.Name : null,
                BackgroundColor = x.BackgroundColor,
                BorderColor = x.BorderColor,
                TitleColor = x.TitleColor,
                TextColor = x.TextColor,
                ButtonColor = x.ButtonColor,
                ButtonTextColor = x.ButtonTextColor,
                ImageUrl = x.ImageUrl
            })
            .FirstOrDefaultAsync();
    }

    public async Task<List<HomeBannerDto>> GetHomeBannersAsync()
    {
        return await _context.HomeBanners
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new HomeBannerDto
            {
                Id = x.Id,
                IsActive = x.IsActive,
                Badge = x.Badge,
                Title = x.Title,
                Description = x.Description,
                ButtonText = x.ButtonText,
                ButtonLink = x.ButtonLink,
                BackgroundType = x.BackgroundType,
                BackgroundColor = x.BackgroundColor,
                GradientColor1 = x.GradientColor1,
                GradientColor2 = x.GradientColor2,
                BackgroundImageUrl = x.BackgroundImageUrl,
                TitleColor = x.TitleColor,
                TextColor = x.TextColor,
                ButtonColor = x.ButtonColor
            })
            .ToListAsync();
    }

    public async Task<List<FeaturedBannerDto>> GetFeaturedBannersAsync()
    {
        return await _context.FeaturedBanners
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new FeaturedBannerDto
            {
                Id = x.Id,
                IsActive = x.IsActive,
                Badge = x.Badge,
                Title = x.Title,
                Description = x.Description,
                ProductId = x.ProductId,
                ProductName = x.Product != null ? x.Product.Name : null,
                BackgroundColor = x.BackgroundColor,
                BorderColor = x.BorderColor,
                TitleColor = x.TitleColor,
                TextColor = x.TextColor,
                ButtonColor = x.ButtonColor,
                ButtonTextColor = x.ButtonTextColor,
                ImageUrl = x.ImageUrl
            })
            .ToListAsync();
    }

    public async Task<HomeBannerDto?> UpdateHomeBannerAsync(int id, UpdateHomeBannerDto dto)
    {
        HomeBanner? banner = await _context.HomeBanners
            .FirstOrDefaultAsync(x => x.Id == id);

        if (banner == null)
        {
            return null;
        }

        banner.IsActive = dto.IsActive;
        banner.Badge = dto.Badge?.Trim();
        banner.Title = dto.Title.Trim();
        banner.Description = dto.Description?.Trim();
        banner.ButtonText = dto.ButtonText?.Trim();
        banner.ButtonLink = dto.ButtonLink?.Trim();
        banner.BackgroundType = dto.BackgroundType.Trim();
        banner.BackgroundColor = dto.BackgroundColor?.Trim();
        banner.GradientColor1 = dto.GradientColor1?.Trim();
        banner.GradientColor2 = dto.GradientColor2?.Trim();
        banner.BackgroundImageUrl = dto.BackgroundImageUrl?.Trim();
        banner.TitleColor = dto.TitleColor?.Trim();
        banner.TextColor = dto.TextColor?.Trim();
        banner.ButtonColor = dto.ButtonColor?.Trim();

        await _context.SaveChangesAsync();

        _logger.LogInformation("Home banner {BannerId} was updated.", id);

        return await _context.HomeBanners
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new HomeBannerDto
            {
                Id = x.Id,
                IsActive = x.IsActive,
                Badge = x.Badge,
                Title = x.Title,
                Description = x.Description,
                ButtonText = x.ButtonText,
                ButtonLink = x.ButtonLink,
                BackgroundType = x.BackgroundType,
                BackgroundColor = x.BackgroundColor,
                GradientColor1 = x.GradientColor1,
                GradientColor2 = x.GradientColor2,
                BackgroundImageUrl = x.BackgroundImageUrl,
                TitleColor = x.TitleColor,
                TextColor = x.TextColor,
                ButtonColor = x.ButtonColor
            })
            .FirstOrDefaultAsync();
    }

    public async Task<FeaturedBannerDto?> UpdateFeaturedBannerAsync(int id, UpdateFeaturedBannerDto dto)
    {
        FeaturedBanner? banner = await _context.FeaturedBanners
            .FirstOrDefaultAsync(x => x.Id == id);

        if (banner == null)
        {
            return null;
        }

        if (dto.ProductId.HasValue)
        {
            bool productExists = await _context.Products
                .AsNoTracking()
                .AnyAsync(x => x.Id == dto.ProductId.Value);

            if (!productExists)
            {
                return null;
            }
        }

        banner.IsActive = dto.IsActive;
        banner.Badge = dto.Badge?.Trim();
        banner.Title = dto.Title.Trim();
        banner.Description = dto.Description?.Trim();
        banner.ProductId = dto.ProductId;
        banner.BackgroundColor = dto.BackgroundColor?.Trim();
        banner.BorderColor = dto.BorderColor?.Trim();
        banner.TitleColor = dto.TitleColor?.Trim();
        banner.TextColor = dto.TextColor?.Trim();
        banner.ButtonColor = dto.ButtonColor?.Trim();
        banner.ButtonTextColor = dto.ButtonTextColor?.Trim();
        banner.ImageUrl = dto.ImageUrl?.Trim();

        await _context.SaveChangesAsync();

        _logger.LogInformation("Featured banner {BannerId} was updated.", id);

        return await GetFeaturedBannerByIdAsync(id);
    }

    private async Task<FeaturedBannerDto?> GetFeaturedBannerByIdAsync(int id)
    {
        return await _context.FeaturedBanners
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new FeaturedBannerDto
            {
                Id = x.Id,
                IsActive = x.IsActive,
                Badge = x.Badge,
                Title = x.Title,
                Description = x.Description,
                ProductId = x.ProductId,
                ProductName = x.Product != null ? x.Product.Name : null,
                BackgroundColor = x.BackgroundColor,
                BorderColor = x.BorderColor,
                TitleColor = x.TitleColor,
                TextColor = x.TextColor,
                ButtonColor = x.ButtonColor,
                ButtonTextColor = x.ButtonTextColor,
                ImageUrl = x.ImageUrl
            })
            .FirstOrDefaultAsync();
    }

}
