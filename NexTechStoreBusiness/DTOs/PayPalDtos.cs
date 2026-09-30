using System.ComponentModel.DataAnnotations;

namespace NexTechStoreBusiness.DTOs;

public class CreatePayPalOrderDto
{
    [Required]
    [MinLength(1)]
    public List<CreateOrderItemDto> Items { get; set; } = new();

    [Required]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    public string Phone { get; set; } = string.Empty;

    [Required]
    public string City { get; set; } = string.Empty;

    [Required]
    public string StateProvinceRegion { get; set; } = string.Empty;

    [Required]
    public string Address { get; set; } = string.Empty;

    [Required]
    public string PostalCode { get; set; } = string.Empty;

    [StringLength(2, MinimumLength = 2)]
    public string CountryCode { get; set; } = "SA";

    // Optional manual display currency. If omitted, the backend maps the country to a currency.
    [StringLength(3, MinimumLength = 3)]
    public string? CurrencyCode { get; set; }
}

public class CreatePayPalOrderResponseDto
{
    public string PayPalOrderId { get; set; } = string.Empty;
    public string PaymentCurrencyCode { get; set; } = string.Empty;
    public decimal PaymentAmount { get; set; }
    public string DisplayCurrencyCode { get; set; } = string.Empty;
    public decimal DisplayAmount { get; set; }
    public decimal BaseTotalSar { get; set; }
    public decimal DisplayExchangeRate { get; set; }
    public Guid PaymentSessionId { get; set; }
}

public class CapturePayPalOrderResponseDto
{
    public string PayPalOrderId { get; set; } = string.Empty;
    public string PayPalStatus { get; set; } = string.Empty;
    public OrderDto? Order { get; set; }
}
