namespace NexTechStoreDataAccess.Entities;

public class HomeBanner
{
    public int Id { get; set; }
    public bool IsActive { get; set; }
    public string? Badge { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ButtonText { get; set; }
    public string? ButtonLink { get; set; }
    public string BackgroundType { get; set; } = string.Empty;
    public string? BackgroundColor { get; set; }
    public string? GradientColor1 { get; set; }
    public string? GradientColor2 { get; set; }
    public string? BackgroundImageUrl { get; set; }
    public string? TitleColor { get; set; }
    public string? TextColor { get; set; }
    public string? ButtonColor { get; set; }
    public DateTime CreatedAt { get; set; }
}
