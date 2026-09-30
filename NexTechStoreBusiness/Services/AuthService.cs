using System.Security.Cryptography;
using System.Text;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;
using NexTechStoreDataAccess.Context;
using NexTechStoreDataAccess.Entities;

namespace NexTechStoreBusiness.Services;

public class AuthService : IAuthService
{
    private readonly NexTechStoreDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        NexTechStoreDbContext context,
        IPasswordHasher<User> passwordHasher,
        ITokenService tokenService,
        IConfiguration configuration,
        ILogger<AuthService> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<(AuthResponseDto User, string AccessToken, string RefreshToken)?> RegisterAsync(RegisterDto dto)
    {
        string email = dto.Email.Trim().ToLowerInvariant();

        bool emailExists = await _context.Users
            .AsNoTracking()
            .AnyAsync(x => x.Email == email);

        if (emailExists)
        {
            return null;
        }

        Role? customerRole = await _context.Roles
            .FirstOrDefaultAsync(x => x.Name == "Customer");

        if (customerRole == null)
        {
            throw new InvalidOperationException("Customer role was not found.");
        }

        User user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            Phone = dto.Phone.Trim(),
            RoleId = customerRole.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        user.Role = customerRole;

        return await CreateLoginResultAsync(user);
    }

    public async Task<(AuthResponseDto User, string AccessToken, string RefreshToken)?> LoginAsync(LoginDto dto)
    {
        string email = dto.Email.Trim().ToLowerInvariant();

        User? user = await _context.Users
            .Include(x => x.Role)
            .FirstOrDefaultAsync(x => x.Email == email);

        if (user == null || !user.IsActive || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            return null;
        }

        PasswordVerificationResult passwordResult =
            _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);

        if (passwordResult == PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (passwordResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);
            await _context.SaveChangesAsync();
        }

        return await CreateLoginResultAsync(user);
    }

    /// <summary>
    /// Validates the Google ID token on the server and then uses the existing JWT system.
    /// The browser never gets to choose the user id, email, role or final account identity.
    /// </summary>
    public async Task<(AuthResponseDto User, string AccessToken, string RefreshToken)?> GoogleLoginAsync(string credential)
    {
        string clientId = _configuration["Google:ClientId"]?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new InvalidOperationException("Google:ClientId is missing from configuration.");
        }

        GoogleJsonWebSignature.Payload payload;

        try
        {
            GoogleJsonWebSignature.ValidationSettings validationSettings =
                new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { clientId }
                };

            payload = await GoogleJsonWebSignature.ValidateAsync(
                credential,
                validationSettings);
        }
        catch (InvalidJwtException exception)
        {
            _logger.LogWarning(exception, "Google ID token validation failed.");
            return null;
        }

        if (string.IsNullOrWhiteSpace(payload.Subject) ||
            string.IsNullOrWhiteSpace(payload.Email) ||
            !payload.EmailVerified)
        {
            _logger.LogWarning("Google login rejected because the token did not contain a verified email and subject.");
            return null;
        }

        string googleId = payload.Subject.Trim();
        string email = payload.Email.Trim().ToLowerInvariant();
        string fullName = string.IsNullOrWhiteSpace(payload.Name)
            ? email.Split('@')[0]
            : payload.Name.Trim();

        // First look for the exact Google account. This is the safest lookup.
        User? user = await _context.Users
            .Include(x => x.Role)
            .FirstOrDefaultAsync(x => x.GoogleId == googleId);

        if (user == null)
        {
            // If the email already exists, link the verified Google account to that user.
            // This lets an existing customer use Google without creating a duplicate account.
            user = await _context.Users
                .Include(x => x.Role)
                .FirstOrDefaultAsync(x => x.Email == email);

            if (user != null)
            {
                if (!string.IsNullOrWhiteSpace(user.GoogleId) && user.GoogleId != googleId)
                {
                    _logger.LogWarning(
                        "Google login rejected because email {Email} is already linked to another Google account.",
                        email);

                    return null;
                }

                user.GoogleId = googleId;

                // Google is allowed to supply a better display name only when the local name is empty.
                if (string.IsNullOrWhiteSpace(user.FullName))
                {
                    user.FullName = fullName;
                }

                await _context.SaveChangesAsync();
            }
        }

        if (user == null)
        {
            Role? customerRole = await _context.Roles
                .FirstOrDefaultAsync(x => x.Name == "Customer");

            if (customerRole == null)
            {
                throw new InvalidOperationException("Customer role was not found.");
            }

            // Google does not provide the store phone number in this flow.
            // The customer can add it later from the profile/checkout page.
            user = new User
            {
                FullName = fullName,
                Email = email,
                Phone = string.Empty,
                PasswordHash = null,
                GoogleId = googleId,
                RoleId = customerRole.Id,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                Role = customerRole
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
        }

        if (!user.IsActive)
        {
            return null;
        }

        return await CreateLoginResultAsync(user);
    }

    public async Task<(AuthResponseDto User, string AccessToken, string RefreshToken)?> RefreshTokenAsync(string refreshToken)
    {
        string tokenHash = HashRefreshToken(refreshToken);

        RefreshToken? savedToken = await _context.RefreshTokens
            .Include(x => x.User)
            .ThenInclude(x => x.Role)
            .FirstOrDefaultAsync(x => x.Token == tokenHash);

        if (savedToken == null || savedToken.RevokedAt != null || savedToken.ExpiresAt <= DateTime.UtcNow)
        {
            return null;
        }

        if (!savedToken.User.IsActive)
        {
            return null;
        }

        // Rotate the refresh token so the old token cannot be reused.
        savedToken.RevokedAt = DateTime.UtcNow;

        string accessToken = _tokenService.CreateAccessToken(savedToken.User);
        string newRefreshToken = _tokenService.CreateRefreshToken();

        _context.RefreshTokens.Add(new RefreshToken
        {
            UserId = savedToken.UserId,
            Token = HashRefreshToken(newRefreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(_tokenService.RefreshTokenDays),
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        return (BuildAuthResponse(savedToken.User), accessToken, newRefreshToken);
    }

    public async Task LogoutAsync(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        string tokenHash = HashRefreshToken(refreshToken);

        RefreshToken? token = await _context.RefreshTokens
            .FirstOrDefaultAsync(x => x.Token == tokenHash && x.RevokedAt == null);

        if (token != null)
        {
            token.RevokedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    public async Task<AuthResponseDto?> GetCurrentUserAsync(int userId)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(x => x.Id == userId && x.IsActive)
            .Select(x => new AuthResponseDto
            {
                Id = x.Id,
                FullName = x.FullName,
                Email = x.Email,
                Phone = x.Phone,
                Role = x.Role.Name,
                IsGoogleAccount = x.GoogleId != null
            })
            .FirstOrDefaultAsync();
    }

    public async Task<AuthResponseDto?> UpdateProfileAsync(int userId, UpdateProfileDto dto)
    {
        User? user = await _context.Users
            .Include(x => x.Role)
            .FirstOrDefaultAsync(x => x.Id == userId && x.IsActive);

        if (user == null)
        {
            return null;
        }

        user.FullName = dto.FullName.Trim();
        user.Phone = dto.Phone.Trim();

        await _context.SaveChangesAsync();

        return BuildAuthResponse(user);
    }

    public async Task<bool> ChangePasswordAsync(int userId, ChangePasswordDto dto)
    {
        User? user = await _context.Users
            .FirstOrDefaultAsync(x => x.Id == userId && x.IsActive);

        // A Google-only account has no local password to verify here.
        if (user == null || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            return false;
        }

        PasswordVerificationResult result = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            dto.CurrentPassword);

        if (result == PasswordVerificationResult.Failed)
        {
            return false;
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, dto.NewPassword);

        List<RefreshToken> tokens = await _context.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ToListAsync();

        foreach (RefreshToken token in tokens)
        {
            token.RevokedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        return true;
    }

    private async Task<(AuthResponseDto User, string AccessToken, string RefreshToken)> CreateLoginResultAsync(User user)
    {
        // Ensure the role is loaded before the token is created.
        if (user.Role == null)
        {
            await _context.Entry(user).Reference(x => x.Role).LoadAsync();
        }

        string accessToken = _tokenService.CreateAccessToken(user);
        string refreshToken = _tokenService.CreateRefreshToken();

        _context.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            Token = HashRefreshToken(refreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(_tokenService.RefreshTokenDays),
            CreatedAt = DateTime.UtcNow
        });

        await _context.SaveChangesAsync();

        return (BuildAuthResponse(user), accessToken, refreshToken);
    }

    private static AuthResponseDto BuildAuthResponse(User user)
    {
        return new AuthResponseDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Phone = user.Phone,
            Role = user.Role.Name,
            IsGoogleAccount = user.GoogleId != null
        };
    }

    private static string HashRefreshToken(string refreshToken)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));
        return Convert.ToHexString(bytes);
    }
}
