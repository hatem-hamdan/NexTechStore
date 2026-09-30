using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;
using NexTechStoreDataAccess.Context;
using NexTechStoreDataAccess.Entities;

namespace NexTechStoreBusiness.Services;

public class CategoryService : ICategoryService
{
    private readonly NexTechStoreDbContext _context;
    private readonly ILogger<CategoryService> _logger;

    public CategoryService(NexTechStoreDbContext context, ILogger<CategoryService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<CategoryDto>> GetAllAsync(bool admin = false)
    {
        IQueryable<Category> query = _context.Categories.AsNoTracking();

        if (!admin)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query
            .OrderBy(x => x.Name)
            .Select(x => new CategoryDto
            {
                Id = x.Id,
                Name = x.Name,
                IsActive = x.IsActive
            })
            .ToListAsync();
    }

    public async Task<CategoryDto?> GetByIdAsync(int id)
    {
        return await _context.Categories
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new CategoryDto
            {
                Id = x.Id,
                Name = x.Name,
                IsActive = x.IsActive
            })
            .FirstOrDefaultAsync();
    }

    public async Task<CategoryDto?> CreateAsync(CreateCategoryDto dto)
    {
        string name = dto.Name.Trim();

        bool exists = await _context.Categories
            .AsNoTracking()
            .AnyAsync(x => x.Name == name);

        if (exists)
        {
            return null;
        }

        Category category = new Category
        {
            Name = name,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Category {CategoryId} was created.", category.Id);

        return await GetByIdAsync(category.Id);
    }

    public async Task<CategoryDto?> UpdateAsync(int id, UpdateCategoryDto dto)
    {
        Category? category = await _context.Categories
            .FirstOrDefaultAsync(x => x.Id == id);

        if (category == null)
        {
            return null;
        }

        string name = dto.Name.Trim();

        bool duplicate = await _context.Categories
            .AsNoTracking()
            .AnyAsync(x => x.Id != id && x.Name == name);

        if (duplicate)
        {
            return null;
        }

        category.Name = name;
        category.IsActive = dto.IsActive;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Category {CategoryId} was updated.", id);

        return await GetByIdAsync(id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        Category? category = await _context.Categories
            .FirstOrDefaultAsync(x => x.Id == id);

        if (category == null)
        {
            return false;
        }

        bool hasProducts = await _context.Products
            .AsNoTracking()
            .AnyAsync(x => x.CategoryId == id);

        if (hasProducts)
        {
            return false;
        }

        category.IsActive = false;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Category {CategoryId} was deactivated.", id);

        return true;
    }
}
