using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;
using NexTechStoreDataAccess.Context;
using NexTechStoreDataAccess.Entities;

namespace NexTechStoreBusiness.Services;

public class AddressService : IAddressService
{
    private readonly NexTechStoreDbContext _context;
    private readonly ILogger<AddressService> _logger;

    public AddressService(NexTechStoreDbContext context, ILogger<AddressService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<AddressDto>> GetMyAddressesAsync(int userId)
    {
        return await BuildQuery(userId)
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.Id)
            .ToListAsync();
    }

    public async Task<AddressDto?> GetByIdAsync(int userId, int id)
    {
        return await BuildQuery(userId)
            .Where(x => x.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<AddressDto?> CreateAsync(int userId, CreateAddressDto dto)
    {
        if (dto.IsDefault)
        {
            await ClearDefaultAddressAsync(userId);
        }

        Address address = new Address
        {
            UserId = userId,
            FullName = dto.FullName.Trim(),
            PhoneNumber = dto.PhoneNumber.Trim(),
            CountryCode = dto.CountryCode.Trim().ToUpperInvariant(),
            City = dto.City.Trim(),
            StateProvinceRegion = dto.StateProvinceRegion.Trim(),
            AddressLine = dto.Address.Trim(),
            PostalCode = dto.PostalCode.Trim(),
            IsDefault = dto.IsDefault
        };

        _context.Addresses.Add(address);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Address {AddressId} was created for user {UserId}.",
            address.Id,
            userId);

        return await GetByIdAsync(userId, address.Id);
    }

    public async Task<AddressDto?> UpdateAsync(int userId, int id, UpdateAddressDto dto)
    {
        Address? address = await _context.Addresses
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

        if (address == null)
        {
            return null;
        }

        if (dto.IsDefault)
        {
            await ClearDefaultAddressAsync(userId, id);
        }

        address.FullName = dto.FullName.Trim();
        address.PhoneNumber = dto.PhoneNumber.Trim();
        address.CountryCode = dto.CountryCode.Trim().ToUpperInvariant();
        address.City = dto.City.Trim();
        address.StateProvinceRegion = dto.StateProvinceRegion.Trim();
        address.AddressLine = dto.Address.Trim();
        address.PostalCode = dto.PostalCode.Trim();
        address.IsDefault = dto.IsDefault;

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Address {AddressId} was updated for user {UserId}.",
            id,
            userId);

        return await GetByIdAsync(userId, id);
    }

    public async Task<bool> DeleteAsync(int userId, int id)
    {
        Address? address = await _context.Addresses
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

        if (address == null)
        {
            return false;
        }

        _context.Addresses.Remove(address);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Address {AddressId} was deleted for user {UserId}.",
            id,
            userId);

        return true;
    }

    private IQueryable<AddressDto> BuildQuery(int userId)
    {
        return _context.Addresses
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => new AddressDto
            {
                Id = x.Id,
                FullName = x.FullName,
                PhoneNumber = x.PhoneNumber,
                CountryCode = x.CountryCode,
                City = x.City,
                StateProvinceRegion = x.StateProvinceRegion,
                Address = x.AddressLine,
                PostalCode = x.PostalCode,
                IsDefault = x.IsDefault
            });
    }

    private async Task ClearDefaultAddressAsync(int userId, int? exceptId = null)
    {
        List<Address> defaults = await _context.Addresses
            .Where(x => x.UserId == userId &&
                        x.IsDefault &&
                        (!exceptId.HasValue || x.Id != exceptId.Value))
            .ToListAsync();

        foreach (Address address in defaults)
        {
            address.IsDefault = false;
        }
    }
}
