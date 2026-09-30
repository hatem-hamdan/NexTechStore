namespace NexTechStoreDataAccess.Entities;

public class Order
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

    // SAR is always the source-of-truth currency for products and orders.
    public decimal SubTotal { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal Total { get; set; }

    // Currency snapshot used when the customer checked out.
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

    public User User { get; set; } = null!;
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
