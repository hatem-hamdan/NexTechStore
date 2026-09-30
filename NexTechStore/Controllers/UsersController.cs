using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStore.Controllers;

[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController : BaseController
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _userService.GetAllAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        UserDto? user = await _userService.GetByIdAsync(id);

        if (user == null)
        {
            return NotFound(new { message = "المستخدم غير موجود." });
        }

        return Ok(user);
    }

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateUserStatusDto dto)
    {
        if (id == GetUserId())
        {
            return BadRequest(new { message = "لا يمكنك تعطيل حساب الأدمن الذي تستخدمه حاليًا." });
        }

        bool updated = await _userService.UpdateStatusAsync(id, dto.IsActive);

        if (!updated)
        {
            return NotFound(new { message = "المستخدم غير موجود." });
        }

        return Ok(new { message = "تم تحديث حالة المستخدم." });
    }
}
