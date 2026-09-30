using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStore.Controllers;

[Route("api/orders")]
[Authorize]
public class OrdersController : BaseController
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Create(CreateOrderDto dto)
    {
        OrderDto? order = await _orderService.CreateAsync(GetUserId(), dto);

        if (order == null)
        {
            return BadRequest(new { message = "تعذر إنشاء الطلب. تحقق من المنتجات والكميات وطريقة الدفع." });
        }

        return Ok(order);
    }

    [HttpGet("my-orders")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetMyOrders()
    {
        return Ok(await _orderService.GetMyOrdersAsync(GetUserId()));
    }

    [HttpGet("my-orders/{id:int}")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> GetMyOrderById(int id)
    {
        OrderDto? order = await _orderService.GetMyOrderByIdAsync(GetUserId(), id);

        if (order == null)
        {
            return NotFound(new { message = "الطلب غير موجود." });
        }

        return Ok(order);
    }

    [HttpPost("my-orders/{id:int}/cancel")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Cancel(int id)
    {
        bool cancelled = await _orderService.CancelAsync(GetUserId(), id);

        if (!cancelled)
        {
            return BadRequest(new { message = "لا يمكن إلغاء الطلب في حالته الحالية." });
        }

        return Ok(new { message = "تم إلغاء الطلب." });
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _orderService.GetAllAsync());
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetById(int id)
    {
        OrderDto? order = await _orderService.GetByIdAsync(id);

        if (order == null)
        {
            return NotFound(new { message = "الطلب غير موجود." });
        }

        return Ok(order);
    }

    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateOrderStatusDto dto)
    {
        bool updated = await _orderService.UpdateStatusAsync(id, dto.OrderStatus.Trim());

        if (!updated)
        {
            return BadRequest(new { message = "حالة الطلب غير صالحة أو لا يمكن تغييرها." });
        }

        return Ok(new { message = "تم تحديث حالة الطلب." });
    }
}
