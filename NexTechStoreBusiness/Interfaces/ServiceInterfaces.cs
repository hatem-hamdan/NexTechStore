using NexTechStoreBusiness.DTOs;

namespace NexTechStoreBusiness.Interfaces;

public interface IAuthService
{
    Task<(AuthResponseDto User, string AccessToken, string RefreshToken)?> RegisterAsync(RegisterDto dto);
    Task<(AuthResponseDto User, string AccessToken, string RefreshToken)?> LoginAsync(LoginDto dto);
    Task<(AuthResponseDto User, string AccessToken, string RefreshToken)?> GoogleLoginAsync(string credential);
    Task<(AuthResponseDto User, string AccessToken, string RefreshToken)?> RefreshTokenAsync(string refreshToken);
    Task LogoutAsync(string? refreshToken);
    Task<AuthResponseDto?> GetCurrentUserAsync(int userId);
    Task<AuthResponseDto?> UpdateProfileAsync(int userId, UpdateProfileDto dto);
    Task<bool> ChangePasswordAsync(int userId, ChangePasswordDto dto);
}

public interface IProductService
{
    Task<List<ProductDto>> GetAllAsync(string? search = null, int? categoryId = null, decimal? minPrice = null, decimal? maxPrice = null, bool admin = false);
    Task<ProductDto?> GetByIdAsync(int id, bool admin = false);
    Task<ProductDto?> CreateAsync(CreateProductDto dto);
    Task<ProductDto?> UpdateAsync(int id, UpdateProductDto dto);
    Task<bool> DeleteAsync(int id);
}

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllAsync(bool admin = false);
    Task<CategoryDto?> GetByIdAsync(int id);
    Task<CategoryDto?> CreateAsync(CreateCategoryDto dto);
    Task<CategoryDto?> UpdateAsync(int id, UpdateCategoryDto dto);
    Task<bool> DeleteAsync(int id);
}

public interface IAddressService
{
    Task<List<AddressDto>> GetMyAddressesAsync(int userId);
    Task<AddressDto?> GetByIdAsync(int userId, int id);
    Task<AddressDto?> CreateAsync(int userId, CreateAddressDto dto);
    Task<AddressDto?> UpdateAsync(int userId, int id, UpdateAddressDto dto);
    Task<bool> DeleteAsync(int userId, int id);
}

public interface IOrderService
{
    Task<OrderDto?> CreateAsync(int userId, CreateOrderDto dto);
    Task<List<OrderDto>> GetMyOrdersAsync(int userId);
    Task<OrderDto?> GetMyOrderByIdAsync(int userId, int id);
    Task<bool> CancelAsync(int userId, int id);
    Task<List<OrderDto>> GetAllAsync();
    Task<OrderDto?> GetByIdAsync(int id);
    Task<bool> UpdateStatusAsync(int id, string status);
}

public interface IReviewService
{
    Task<List<ReviewDto>> GetProductReviewsAsync(int productId);
    Task<ReviewDto?> CreateAsync(int userId, CreateReviewDto dto);
    Task<bool> DeleteAsync(int userId, int id, bool isAdmin);
}

public interface IStoreSettingsService
{
    Task<StoreSettingsDto?> GetAsync();
    Task<StoreSettingsDto?> UpdateAsync(UpdateStoreSettingsDto dto);
}

public interface IBannerService
{
    Task<HomeBannerDto?> GetActiveHomeBannerAsync();
    Task<FeaturedBannerDto?> GetActiveFeaturedBannerAsync();
    Task<List<HomeBannerDto>> GetHomeBannersAsync();
    Task<List<FeaturedBannerDto>> GetFeaturedBannersAsync();
    Task<HomeBannerDto?> UpdateHomeBannerAsync(int id, UpdateHomeBannerDto dto);
    Task<FeaturedBannerDto?> UpdateFeaturedBannerAsync(int id, UpdateFeaturedBannerDto dto);
}

public interface IUserService
{
    Task<List<UserDto>> GetAllAsync();
    Task<UserDto?> GetByIdAsync(int id);
    Task<bool> UpdateStatusAsync(int id, bool isActive);
}

public interface IDashboardService
{
    Task<object> GetDashboardAsync();
}


public interface ICurrencyService
{
    string GetCurrencyForCountry(string? countryCode);
    bool IsSupportedCurrency(string currencyCode);
    bool IsPayPalCurrency(string currencyCode);
    bool IsPayPalAvailableForCountry(string? countryCode);
    string GetPayPalCurrencyForCountry(string? countryCode);
    Task<CurrencyQuoteResponseDto> GetQuoteAsync(decimal amountSar, string currencyCode, string? countryCode = null);
    Task<List<CurrencyOptionDto>> GetOptionsAsync();
}

public interface IPayPalService
{
    Task<PayPalCreateResult> CreateOrderAsync(
        string currencyCode,
        decimal amount,
        string customId,
        PayPalShippingInfo shipping,
        CancellationToken cancellationToken = default);
    Task<string> AuthorizeOrderAsync(string paypalOrderId, CancellationToken cancellationToken = default);
    Task<string> CaptureAuthorizationAsync(string authorizationId, CancellationToken cancellationToken = default);
    Task RefundCaptureAsync(string captureId, CancellationToken cancellationToken = default);
    Task VoidAuthorizationAsync(string authorizationId, CancellationToken cancellationToken = default);
}

// Shipping address sent to PayPal, so the customer does not type it again.
public record PayPalShippingInfo(
    string FullName,
    string AddressLine1,
    string City,
    string StateProvinceRegion,
    string PostalCode,
    string CountryCode);

public record PayPalCreateResult(string OrderId, string Status);

public interface IPaymentService
{
    Task<CreatePayPalOrderResponseDto?> CreatePayPalOrderAsync(int userId, CreatePayPalOrderDto dto, CancellationToken cancellationToken = default);
    Task<CapturePayPalOrderResponseDto?> CapturePayPalOrderAsync(int userId, string paypalOrderId, CancellationToken cancellationToken = default);
}
