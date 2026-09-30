namespace NexTechStoreDataAccess.Entities;

public class StoreSetting
{
    public int Id { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal? FreeShippingMinimum { get; set; }
}
