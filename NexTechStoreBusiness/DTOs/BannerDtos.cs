using System.ComponentModel.DataAnnotations;

namespace NexTechStoreBusiness.DTOs;

public class HomeBannerDto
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
}

public class UpdateHomeBannerDto
{
    public bool IsActive { get; set; }
    [Required]
    public string Title { get; set; } = string.Empty;
    public string? Badge { get; set; }
    public string? Description { get; set; }
    public string? ButtonText { get; set; }
    public string? ButtonLink { get; set; }
    [Required]
    public string BackgroundType { get; set; } = "solid";
    public string? BackgroundColor { get; set; }
    public string? GradientColor1 { get; set; }
    public string? GradientColor2 { get; set; }
    public string? BackgroundImageUrl { get; set; }
    public string? TitleColor { get; set; }
    public string? TextColor { get; set; }
    public string? ButtonColor { get; set; }
}

public class FeaturedBannerDto
{
    public int Id { get; set; }
    public bool IsActive { get; set; }
    public string? Badge { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? ProductId { get; set; }
    public string? ProductName { get; set; }
    public string? BackgroundColor { get; set; }
    public string? BorderColor { get; set; }
    public string? TitleColor { get; set; }
    public string? TextColor { get; set; }
    public string? ButtonColor { get; set; }
    public string? ButtonTextColor { get; set; }
    public string? ImageUrl { get; set; }
}

public class UpdateFeaturedBannerDto
{
    public bool IsActive { get; set; }
    [Required]
    public string Title { get; set; } = string.Empty;
    public string? Badge { get; set; }
    public string? Description { get; set; }
    public int? ProductId { get; set; }
    public string? BackgroundColor { get; set; }
    public string? BorderColor { get; set; }
    public string? TitleColor { get; set; }
    public string? TextColor { get; set; }
    public string? ButtonColor { get; set; }
    public string? ButtonTextColor { get; set; }
    public string? ImageUrl { get; set; }
}
