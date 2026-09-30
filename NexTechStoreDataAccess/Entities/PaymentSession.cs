namespace NexTechStoreDataAccess.Entities;

/// <summary>
/// Server-side snapshot of a PayPal checkout before payment is captured.
/// The browser never controls the final amount stored here.
/// </summary>
public class PaymentSession
{
    public Guid Id { get; set; }
    public int UserId { get; set; }

    public string? PayPalOrderId { get; set; }
    public string? PayPalAuthorizationId { get; set; }

    public string ItemsJson { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string CountryCode { get; set; } = "SA";
    public string City { get; set; } = string.Empty;
    public string StateProvinceRegion { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;

    public decimal BaseSubTotalSar { get; set; }
    public decimal BaseShippingCostSar { get; set; }
    public decimal BaseTotalSar { get; set; }

    public string DisplayCurrencyCode { get; set; } = "SAR";
    public decimal DisplayExchangeRate { get; set; }
    public decimal DisplayTotal { get; set; }

    // PayPal can support a smaller set of currencies than the storefront.
    public string PaymentCurrencyCode { get; set; } = "USD";
    public decimal PaymentExchangeRate { get; set; }
    public decimal PaymentAmount { get; set; }

    public string Status { get; set; } = "Created";
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CapturedAt { get; set; }
}
