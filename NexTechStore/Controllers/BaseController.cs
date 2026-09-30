using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace NexTechStore.Controllers;

[ApiController]
[Produces("application/json")]
public abstract class BaseController : ControllerBase
{
    protected int GetUserId()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userId, out int id))
        {
            throw new UnauthorizedAccessException();
        }

        return id;
    }
}
