namespace NexTechStoreDataAccess.Entities;

public class FeaturedBanner
{
    public int Id { get; set; }
    public bool IsActive { get; set; }
    public string? Badge { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? ProductId { get; set; }
    public string? BackgroundColor { get; set; }
    public string? BorderColor { get; set; }
    public string? TitleColor { get; set; }
    public string? TextColor { get; set; }
    public string? ButtonColor { get; set; }
    public string? ButtonTextColor { get; set; }
    public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; }

    public Product? Product { get; set; }
}
