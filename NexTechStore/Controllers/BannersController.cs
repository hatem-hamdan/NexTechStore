using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStore.Controllers;

[Route("api/banners")]
public class BannersController : BaseController
{
    private readonly IBannerService _bannerService;

    public BannersController(IBannerService bannerService)
    {
        _bannerService = bannerService;
    }

    [HttpGet("home")]
    [AllowAnonymous]
    public async Task<IActionResult> GetActiveHomeBanner()
    {
        HomeBannerDto? banner = await _bannerService.GetActiveHomeBannerAsync();

        if (banner == null)
        {
            return NotFound(new { message = "لا يوجد Hero Banner فعال." });
        }

        return Ok(banner);
    }

    [HttpGet("featured")]
    [AllowAnonymous]
    public async Task<IActionResult> GetActiveFeaturedBanner()
    {
        FeaturedBannerDto? banner = await _bannerService.GetActiveFeaturedBannerAsync();

        if (banner == null)
        {
            return NotFound(new { message = "لا يوجد Featured Banner فعال." });
        }

        return Ok(banner);
    }

    [HttpGet("admin/home")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetHomeBanners()
    {
        return Ok(await _bannerService.GetHomeBannersAsync());
    }

    [HttpGet("admin/featured")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetFeaturedBanners()
    {
        return Ok(await _bannerService.GetFeaturedBannersAsync());
    }

    [HttpPut("admin/home/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateHomeBanner(int id, UpdateHomeBannerDto dto)
    {
        HomeBannerDto? banner = await _bannerService.UpdateHomeBannerAsync(id, dto);

        if (banner == null)
        {
            return NotFound(new { message = "Hero Banner غير موجود." });
        }

        return Ok(banner);
    }

    [HttpPut("admin/featured/{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateFeaturedBanner(int id, UpdateFeaturedBannerDto dto)
    {
        FeaturedBannerDto? banner = await _bannerService.UpdateFeaturedBannerAsync(id, dto);

        if (banner == null)
        {
            return BadRequest(new { message = "الـ Banner أو المنتج غير موجود." });
        }

        return Ok(banner);
    }
}
