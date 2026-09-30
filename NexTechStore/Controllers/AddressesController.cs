using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStore.Controllers;

[Route("api/addresses")]
[Authorize(Roles = "Customer")]
public class AddressesController : BaseController
{
    private readonly IAddressService _addressService;

    public AddressesController(IAddressService addressService)
    {
        _addressService = addressService;
    }

    [HttpGet]
    public async Task<IActionResult> GetMyAddresses()
    {
        return Ok(await _addressService.GetMyAddressesAsync(GetUserId()));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        AddressDto? address = await _addressService.GetByIdAsync(GetUserId(), id);

        if (address == null)
        {
            return NotFound(new { message = "العنوان غير موجود." });
        }

        return Ok(address);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateAddressDto dto)
    {
        AddressDto? address = await _addressService.CreateAsync(GetUserId(), dto);
        return Ok(address);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateAddressDto dto)
    {
        AddressDto? address = await _addressService.UpdateAsync(GetUserId(), id, dto);

        if (address == null)
        {
            return NotFound(new { message = "العنوان غير موجود." });
        }

        return Ok(address);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        bool deleted = await _addressService.DeleteAsync(GetUserId(), id);

        if (!deleted)
        {
            return NotFound(new { message = "العنوان غير موجود." });
        }

        return Ok(new { message = "تم حذف العنوان." });
    }
}
