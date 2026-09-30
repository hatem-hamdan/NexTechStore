using System.ComponentModel.DataAnnotations;

namespace NexTechStoreBusiness.DTOs;

public class CreateOrderDto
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

    [Required]
    public string PaymentMethod { get; set; } = "CashOnDelivery";

    [StringLength(2, MinimumLength = 2)]
    public string CountryCode { get; set; } = "SA";

    // Optional manual currency. If omitted, the backend chooses the currency from CountryCode.
    [StringLength(3, MinimumLength = 3)]
    public string? CurrencyCode { get; set; }
}

public class CreateOrderItemDto
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; }
}

public class OrderDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string CountryCode { get; set; } = "SA";
    public string City { get; set; } = string.Empty;
    public string StateProvinceRegion { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;

    // Product prices and the order total are always stored in SAR as the source of truth.
    public decimal SubTotal { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal Total { get; set; }

    // These values are the converted amounts shown to the customer.
    public string CurrencyCode { get; set; } = "SAR";
    public decimal ExchangeRate { get; set; }
    public decimal ConvertedSubTotal { get; set; }
    public decimal ConvertedShippingCost { get; set; }
    public decimal ConvertedTotal { get; set; }

    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
    public string OrderStatus { get; set; } = string.Empty;
    public string? PayPalOrderId { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
}

public class OrderItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}

public class UpdateOrderStatusDto
{
    [Required]
    public string OrderStatus { get; set; } = string.Empty;
}
