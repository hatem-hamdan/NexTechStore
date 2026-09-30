using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStore.Controllers;

[Route("api/payments")]
[Authorize(Roles = "Customer")]
public class PaymentController : BaseController
{
    private readonly IPaymentService _paymentService;

    public PaymentController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpPost("paypal/create-order")]
    public async Task<IActionResult> CreatePayPalOrder(
        CreatePayPalOrderDto dto,
        CancellationToken cancellationToken)
    {
        CreatePayPalOrderResponseDto? result = await _paymentService.CreatePayPalOrderAsync(
            GetUserId(),
            dto,
            cancellationToken);

        if (result == null)
        {
            return BadRequest(new
            {
                message = "تعذر إنشاء طلب PayPal. تحقق من المنتجات والكميات والأسعار."
            });
        }

        return Ok(result);
    }

    [HttpPost("paypal/capture-order/{paypalOrderId}")]
    public async Task<IActionResult> CapturePayPalOrder(
        string paypalOrderId,
        CancellationToken cancellationToken)
    {
        CapturePayPalOrderResponseDto? result = await _paymentService.CapturePayPalOrderAsync(
            GetUserId(),
            paypalOrderId,
            cancellationToken);

        if (result == null)
        {
            return BadRequest(new
            {
                message = "تعذر إتمام عملية الدفع. قد تكون السلة تغيرت أو انتهت جلسة الدفع."
            });
        }

        return Ok(result);
    }
}
