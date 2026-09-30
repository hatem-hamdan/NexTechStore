using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStore.Controllers;

[Route("api/categories")]
public class CategoriesController : BaseController
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _categoryService.GetAllAsync());
    }

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllForAdmin()
    {
        return Ok(await _categoryService.GetAllAsync(true));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(CreateCategoryDto dto)
    {
        CategoryDto? category = await _categoryService.CreateAsync(dto);

        if (category == null)
        {
            return Conflict(new { message = "التصنيف موجود بالفعل." });
        }

        return Ok(category);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, UpdateCategoryDto dto)
    {
        CategoryDto? category = await _categoryService.UpdateAsync(id, dto);

        if (category == null)
        {
            return BadRequest(new { message = "التصنيف غير موجود أو الاسم مستخدم بالفعل." });
        }

        return Ok(category);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        bool deleted = await _categoryService.DeleteAsync(id);

        if (!deleted)
        {
            return BadRequest(new { message = "لا يمكن حذف التصنيف لأنه غير موجود أو مرتبط بمنتجات." });
        }

        return Ok(new { message = "تم تعطيل التصنيف." });
    }
}
