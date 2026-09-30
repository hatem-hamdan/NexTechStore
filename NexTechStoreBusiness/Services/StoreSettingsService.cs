using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;
using NexTechStoreDataAccess.Context;
using NexTechStoreDataAccess.Entities;

namespace NexTechStoreBusiness.Services;

public class StoreSettingsService : IStoreSettingsService
{
    private readonly NexTechStoreDbContext _context;
    private readonly ILogger<StoreSettingsService> _logger;

    public StoreSettingsService(NexTechStoreDbContext context, ILogger<StoreSettingsService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<StoreSettingsDto?> GetAsync()
    {
        return await _context.StoreSettings
            .AsNoTracking()
            .Select(x => new StoreSettingsDto
            {
                Id = x.Id,
                ShippingCost = x.ShippingCost,
                FreeShippingMinimum = x.FreeShippingMinimum
            })
            .FirstOrDefaultAsync();
    }

    public async Task<StoreSettingsDto?> UpdateAsync(UpdateStoreSettingsDto dto)
    {
        StoreSetting? settings = await _context.StoreSettings
            .FirstOrDefaultAsync();

        if (settings == null)
        {
            settings = new StoreSetting();
            _context.StoreSettings.Add(settings);
        }

        settings.ShippingCost = dto.ShippingCost;
        settings.FreeShippingMinimum = dto.FreeShippingMinimum;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Store settings were updated.");

        return await GetAsync();
    }
}
