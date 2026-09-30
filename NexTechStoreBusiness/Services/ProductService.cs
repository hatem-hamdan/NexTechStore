using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;
using NexTechStoreDataAccess.Context;
using NexTechStoreDataAccess.Entities;

namespace NexTechStoreBusiness.Services;

public class ProductService : IProductService
{
    private readonly NexTechStoreDbContext _context;
    private readonly ILogger<ProductService> _logger;

    public ProductService(NexTechStoreDbContext context, ILogger<ProductService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<ProductDto>> GetAllAsync(
        string? search = null,
        int? categoryId = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        bool admin = false)
    {
        IQueryable<Product> query = _context.Products.AsNoTracking();

        if (!admin)
        {
            query = query.Where(x => x.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(x => x.Name.Contains(search) ||
                                     (x.Description != null && x.Description.Contains(search)));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == categoryId.Value);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(x => x.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(x => x.Price <= maxPrice.Value);
        }

        return await query
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new ProductDto
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                Price = x.Price,
                OldPrice = x.OldPrice,
                Stock = x.Stock,
                CategoryId = x.CategoryId,
                CategoryName = x.Category.Name,
                IsActive = x.IsActive,
                Images = x.Images
                    .OrderBy(i => i.DisplayOrder)
                    .Select(i => i.ImageUrl)
                    .ToList()
            })
            .ToListAsync();
    }

    public async Task<ProductDto?> GetByIdAsync(int id, bool admin = false)
    {
        IQueryable<Product> query = _context.Products.AsNoTracking();

        if (!admin)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query
            .Where(x => x.Id == id)
            .Select(x => new ProductDto
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                Price = x.Price,
                OldPrice = x.OldPrice,
                Stock = x.Stock,
                CategoryId = x.CategoryId,
                CategoryName = x.Category.Name,
                IsActive = x.IsActive,
                Images = x.Images
                    .OrderBy(i => i.DisplayOrder)
                    .Select(i => i.ImageUrl)
                    .ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ProductDto?> CreateAsync(CreateProductDto dto)
    {
        bool categoryExists = await _context.Categories
            .AsNoTracking()
            .AnyAsync(x => x.Id == dto.CategoryId && x.IsActive);

        if (!categoryExists)
        {
            return null;
        }

        Product product = new Product
        {
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            Price = dto.Price,
            OldPrice = dto.OldPrice,
            Stock = dto.Stock,
            CategoryId = dto.CategoryId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        foreach (string image in dto.Images.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            product.Images.Add(new ProductImage
            {
                ImageUrl = image.Trim(),
                IsMain = product.Images.Count == 0,
                DisplayOrder = product.Images.Count + 1
            });
        }

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Product {ProductId} was created.", product.Id);

        return await GetByIdAsync(product.Id, true);
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto)
    {
        Product? product = await _context.Products
            .Include(x => x.Images)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (product == null)
        {
            return null;
        }

        bool categoryExists = await _context.Categories
            .AsNoTracking()
            .AnyAsync(x => x.Id == dto.CategoryId && x.IsActive);

        if (!categoryExists)
        {
            return null;
        }

        product.Name = dto.Name.Trim();
        product.Description = dto.Description?.Trim();
        product.Price = dto.Price;
        product.OldPrice = dto.OldPrice;
        product.Stock = dto.Stock;
        product.CategoryId = dto.CategoryId;
        product.IsActive = dto.IsActive;

        _context.ProductImages.RemoveRange(product.Images);

        int displayOrder = 1;
        foreach (string image in dto.Images.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            product.Images.Add(new ProductImage
            {
                ProductId = product.Id,
                ImageUrl = image.Trim(),
                IsMain = displayOrder == 1,
                DisplayOrder = displayOrder
            });

            displayOrder++;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Product {ProductId} was updated.", product.Id);

        return await GetByIdAsync(product.Id, true);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        Product? product = await _context.Products
            .FirstOrDefaultAsync(x => x.Id == id);

        if (product == null)
        {
            return false;
        }

        // Soft delete keeps old order history safe.
        product.IsActive = false;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Product {ProductId} was deactivated.", id);

        return true;
    }
}
