using Microsoft.AspNetCore.Mvc;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStore.Controllers;

[Route("api/currency")]
public class CurrencyController : BaseController
{
    private readonly ICurrencyService _currencyService;

    public CurrencyController(ICurrencyService currencyService)
    {
        _currencyService = currencyService;
    }

    [HttpGet("options")]
    public async Task<IActionResult> GetOptions()
    {
        return Ok(await _currencyService.GetOptionsAsync());
    }

    [HttpGet("payment-options")]
    public IActionResult GetPaymentOptions([FromQuery] string? countryCode = null)
    {
        bool payPalAvailable = _currencyService.IsPayPalAvailableForCountry(countryCode);

        return Ok(new
        {
            PayPalAvailable = payPalAvailable,
            PayPalCurrencyCode = payPalAvailable
                ? _currencyService.GetPayPalCurrencyForCountry(countryCode)
                : null
        });
    }

    [HttpGet("quote")]
    public async Task<IActionResult> GetQuote(
        [FromQuery] decimal amountSar,
        [FromQuery] string? countryCode = null,
        [FromQuery] string? currencyCode = null)
    {
        if (amountSar < 0)
        {
            return BadRequest(new { message = "المبلغ غير صالح." });
        }

        string resolvedCurrency = string.IsNullOrWhiteSpace(currencyCode)
            ? _currencyService.GetCurrencyForCountry(countryCode)
            : currencyCode.Trim().ToUpperInvariant();

        if (!_currencyService.IsSupportedCurrency(resolvedCurrency))
        {
            return BadRequest(new { message = "العملة غير مدعومة." });
        }

        CurrencyQuoteResponseDto quote = await _currencyService.GetQuoteAsync(
            amountSar,
            resolvedCurrency,
            countryCode);

        return Ok(quote);
    }
}
