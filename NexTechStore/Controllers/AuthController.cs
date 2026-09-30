using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStore.Controllers;

[Route("api/auth")]
public class AuthController : BaseController
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;
    private readonly IConfiguration _configuration;

    public AuthController(
        IAuthService authService,
        ILogger<AuthController> logger,
        IConfiguration configuration)
    {
        _authService = authService;
        _logger = logger;
        _configuration = configuration;
    }

    [HttpPost("register")]
    [EnableRateLimiting("Auth")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var result = await _authService.RegisterAsync(dto);

        if (result == null)
        {
            return Conflict(new { message = "البريد الإلكتروني مستخدم بالفعل." });
        }

        SetAuthCookies(result.Value.AccessToken, result.Value.RefreshToken);

        _logger.LogInformation("User {UserId} registered successfully.", result.Value.User.Id);

        return Ok(result.Value.User);
    }

    [HttpPost("login")]
    [EnableRateLimiting("Auth")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var result = await _authService.LoginAsync(dto);

        if (result == null)
        {
            _logger.LogWarning("Failed login attempt for email {Email}.", dto.Email);
            return Unauthorized(new { message = "البريد الإلكتروني أو كلمة المرور غير صحيحة." });
        }

        SetAuthCookies(result.Value.AccessToken, result.Value.RefreshToken);

        _logger.LogInformation("User {UserId} logged in successfully.", result.Value.User.Id);

        return Ok(result.Value.User);
    }


    [HttpPost("google")]
    [EnableRateLimiting("Auth")]
    public async Task<IActionResult> GoogleLogin(GoogleLoginDto dto)
    {
        var result = await _authService.GoogleLoginAsync(dto.Credential);

        if (result == null)
        {
            return Unauthorized(new { message = "تعذر التحقق من حساب Google." });
        }

        SetAuthCookies(result.Value.AccessToken, result.Value.RefreshToken);

        _logger.LogInformation(
            "User {UserId} logged in using Google.",
            result.Value.User.Id);

        return Ok(result.Value.User);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("Auth")]
    public async Task<IActionResult> Refresh()
    {
        if (!Request.Cookies.TryGetValue("refreshToken", out string? refreshToken) ||
            string.IsNullOrWhiteSpace(refreshToken))
        {
            return Unauthorized(new { message = "Refresh token غير موجود." });
        }

        var result = await _authService.RefreshTokenAsync(refreshToken);

        if (result == null)
        {
            DeleteAuthCookies();
            return Unauthorized(new { message = "Refresh token غير صالح أو منتهي." });
        }

        SetAuthCookies(result.Value.AccessToken, result.Value.RefreshToken);

        return Ok(result.Value.User);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout()
    {
        Request.Cookies.TryGetValue("refreshToken", out string? refreshToken);

        await _authService.LogoutAsync(refreshToken);
        DeleteAuthCookies();

        return Ok(new { message = "تم تسجيل الخروج بنجاح." });
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile(UpdateProfileDto dto)
    {
        AuthResponseDto? user = await _authService.UpdateProfileAsync(GetUserId(), dto);

        if (user == null)
        {
            return Unauthorized(new { message = "المستخدم غير موجود أو الحساب غير فعال." });
        }

        return Ok(user);
    }

    [HttpPut("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
    {
        bool changed = await _authService.ChangePasswordAsync(GetUserId(), dto);

        if (!changed)
        {
            return BadRequest(new { message = "كلمة المرور الحالية غير صحيحة." });
        }

        return Ok(new { message = "تم تغيير كلمة المرور بنجاح." });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        AuthResponseDto? user = await _authService.GetCurrentUserAsync(GetUserId());

        if (user == null)
        {
            return Unauthorized(new { message = "المستخدم غير موجود أو الحساب غير فعال." });
        }

        return Ok(user);
    }

    private void SetAuthCookies(string accessToken, string refreshToken)
    {
        CookieOptions accessCookieOptions = CreateCookieOptions();
        accessCookieOptions.MaxAge = TimeSpan.FromMinutes(
            _configuration.GetValue<int>("Jwt:AccessTokenMinutes", 30));

        CookieOptions refreshCookieOptions = CreateCookieOptions();
        refreshCookieOptions.MaxAge = TimeSpan.FromDays(
            _configuration.GetValue<int>("Jwt:RefreshTokenDays", 7));

        Response.Cookies.Append("accessToken", accessToken, accessCookieOptions);
        Response.Cookies.Append("refreshToken", refreshToken, refreshCookieOptions);
    }

    private void DeleteAuthCookies()
    {
        CookieOptions options = CreateCookieOptions();
        options.MaxAge = TimeSpan.Zero;

        Response.Cookies.Delete("accessToken", options);
        Response.Cookies.Delete("refreshToken", options);
    }

    private CookieOptions CreateCookieOptions()
    {
        bool secure = _configuration.GetValue<bool>("Cookies:Secure", false);
        string sameSite = _configuration["Cookies:SameSite"] ?? "Lax";

        return new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = Enum.TryParse<SameSiteMode>(sameSite, true, out SameSiteMode mode)
                ? mode
                : SameSiteMode.Lax,
            Path = "/"
        };
    }
}
