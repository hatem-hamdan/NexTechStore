using System.ComponentModel.DataAnnotations;

namespace NexTechStoreBusiness.DTOs;

public class StoreSettingsDto
{
    public int Id { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal? FreeShippingMinimum { get; set; }
}

public class UpdateStoreSettingsDto
{
    [Range(0, double.MaxValue)]
    public decimal ShippingCost { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? FreeShippingMinimum { get; set; }
}
