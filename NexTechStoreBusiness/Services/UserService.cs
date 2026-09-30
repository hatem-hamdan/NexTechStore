using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;
using NexTechStoreDataAccess.Context;
using NexTechStoreDataAccess.Entities;

namespace NexTechStoreBusiness.Services;

public class UserService : IUserService
{
    private readonly NexTechStoreDbContext _context;
    private readonly ILogger<UserService> _logger;

    public UserService(NexTechStoreDbContext context, ILogger<UserService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<UserDto>> GetAllAsync()
    {
        // This is a simple join query instead of loading all user entities.
        return await (
            from user in _context.Users.AsNoTracking()
            join role in _context.Roles.AsNoTracking()
                on user.RoleId equals role.Id
            orderby user.CreatedAt descending
            select new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                Role = role.Name,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt
            }
        ).ToListAsync();
    }

    public async Task<UserDto?> GetByIdAsync(int id)
    {
        return await (
            from user in _context.Users.AsNoTracking()
            join role in _context.Roles.AsNoTracking()
                on user.RoleId equals role.Id
            where user.Id == id
            select new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                Role = role.Name,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt
            }
        ).FirstOrDefaultAsync();
    }

    public async Task<bool> UpdateStatusAsync(int id, bool isActive)
    {
        User? user = await _context.Users
            .FirstOrDefaultAsync(x => x.Id == id);

        if (user == null)
        {
            return false;
        }

        user.IsActive = isActive;
        await _context.SaveChangesAsync();

        _logger.LogInformation("User {UserId} active status changed to {IsActive}.", id, isActive);

        return true;
    }
}
