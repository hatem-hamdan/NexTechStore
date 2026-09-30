using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStore.Controllers;

[Route("api/store-settings")]
public class StoreSettingsController : BaseController
{
    private readonly IStoreSettingsService _service;

    public StoreSettingsController(IStoreSettingsService service)
    {
        _service = service;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Get()
    {
        StoreSettingsDto? settings = await _service.GetAsync();

        if (settings == null)
        {
            return NotFound(new { message = "إعدادات المتجر غير موجودة." });
        }

        return Ok(settings);
    }

    [HttpPut]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(UpdateStoreSettingsDto dto)
    {
        return Ok(await _service.UpdateAsync(dto));
    }
}
