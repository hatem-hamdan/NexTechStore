using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStore.Controllers;

[Route("api/dashboard")]
[Authorize(Roles = "Admin")]
public class DashboardController : BaseController
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        return Ok(await _dashboardService.GetDashboardAsync());
    }
}
