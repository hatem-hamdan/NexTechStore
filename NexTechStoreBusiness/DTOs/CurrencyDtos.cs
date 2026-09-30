using System.ComponentModel.DataAnnotations;

namespace NexTechStoreBusiness.DTOs;

public class CurrencyQuoteDto
{
    [Required]
    [StringLength(2, MinimumLength = 2)]
    public string? CountryCode { get; set; }

    [StringLength(3, MinimumLength = 3)]
    public string? CurrencyCode { get; set; }
}

public class CurrencyQuoteResponseDto
{
    public string CountryCode { get; set; } = "SA";
    public string CurrencyCode { get; set; } = "SAR";
    public decimal ExchangeRate { get; set; }
    public decimal BaseAmountSar { get; set; }
    public decimal ConvertedAmount { get; set; }
    public DateTime RateDate { get; set; }
}

public class CurrencyOptionDto
{
    public string CurrencyCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
