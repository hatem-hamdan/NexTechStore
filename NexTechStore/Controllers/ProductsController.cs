using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStore.Controllers;

[Route("api/products")]
public class ProductsController : BaseController
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll(
        string? search,
        int? categoryId,
        decimal? minPrice,
        decimal? maxPrice)
    {
        return Ok(await _productService.GetAllAsync(search, categoryId, minPrice, maxPrice));
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(int id)
    {
        ProductDto? product = await _productService.GetByIdAsync(id);

        if (product == null)
        {
            return NotFound(new { message = "المنتج غير موجود." });
        }

        return Ok(product);
    }

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllForAdmin()
    {
        return Ok(await _productService.GetAllAsync(admin: true));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(CreateProductDto dto)
    {
        ProductDto? product = await _productService.CreateAsync(dto);

        if (product == null)
        {
            return BadRequest(new { message = "التصنيف غير موجود أو غير فعال." });
        }

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, UpdateProductDto dto)
    {
        ProductDto? product = await _productService.UpdateAsync(id, dto);

        if (product == null)
        {
            return NotFound(new { message = "المنتج أو التصنيف غير موجود." });
        }

        return Ok(product);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        bool deleted = await _productService.DeleteAsync(id);

        if (!deleted)
        {
            return NotFound(new { message = "المنتج غير موجود." });
        }

        return Ok(new { message = "تم تعطيل المنتج." });
    }
}
