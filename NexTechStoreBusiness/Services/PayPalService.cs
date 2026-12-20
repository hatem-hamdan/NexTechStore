using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStoreBusiness.Services;

public class PayPalService : IPayPalService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PayPalService> _logger;

    public PayPalService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<PayPalService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<PayPalCreateResult> CreateOrderAsync(
        string currencyCode,
        decimal amount,
        string customId,
        PayPalShippingInfo shipping,
        CancellationToken cancellationToken = default)
    {
        string accessToken = await GetAccessTokenAsync(cancellationToken);

        object requestBody = new
        {
            intent = "AUTHORIZE",

            payment_source = new
            {
                paypal = new
                {
                    experience_context = new
                    {
                        // Use the address the customer picked in the store, not the one saved in PayPal.
                        shipping_preference = "SET_PROVIDED_ADDRESS"
                    }
                }
            },

            purchase_units = new[]
            {
                new
                {
                    custom_id = customId,

                    // Send the customer's address to PayPal so they do not enter it again.
                    shipping = new
                    {
                        name = new
                        {
                            full_name = shipping.FullName
                        },
                        address = new
                        {
                            address_line_1 = shipping.AddressLine1,
                            admin_area_2 = shipping.City,
                            admin_area_1 = shipping.StateProvinceRegion,
                            postal_code = shipping.PostalCode,
                            country_code = shipping.CountryCode
                        }
                    },
                    amount = new
                    {
                        currency_code = currencyCode,
                        value = FormatAmount(currencyCode, amount)
                    }
                }
            }
        };

        using HttpRequestMessage request = CreateAuthorizedRequest(
            HttpMethod.Post,
            "v2/checkout/orders",
            accessToken,
            requestBody);

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        await EnsurePayPalSuccessAsync(response, responseBody, "create order");

        using JsonDocument document = JsonDocument.Parse(responseBody);
        JsonElement root = document.RootElement;

        return new PayPalCreateResult(
            root.GetProperty("id").GetString() ?? throw new InvalidOperationException("PayPal order id was missing."),
            root.GetProperty("status").GetString() ?? "CREATED");
    }

    public async Task VoidAuthorizationAsync(
        string authorizationId,
        CancellationToken cancellationToken = default)
    {
        string accessToken = await GetAccessTokenAsync(cancellationToken);

        using HttpRequestMessage request = CreateAuthorizedRequest(
            HttpMethod.Post,
            $"v2/payments/authorizations/{authorizationId}/void",
            accessToken,
            new { });

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        await EnsurePayPalSuccessAsync(response, responseBody, "void authorization");
    }

    public async Task<string> CaptureAuthorizationAsync(
        string authorizationId,
        CancellationToken cancellationToken = default)
    {
        string accessToken = await GetAccessTokenAsync(cancellationToken);

        using HttpRequestMessage request = CreateAuthorizedRequest(
            HttpMethod.Post,
            $"v2/payments/authorizations/{authorizationId}/capture",
            accessToken,
            new { });

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        await EnsurePayPalSuccessAsync(response, responseBody, "capture authorization");

        using JsonDocument document = JsonDocument.Parse(responseBody);

        return document.RootElement
            .GetProperty("id")
            .GetString()
            ?? throw new InvalidOperationException("PayPal capture id was missing.");
    }

    public async Task RefundCaptureAsync(
        string captureId,
        CancellationToken cancellationToken = default)
    {
        string accessToken = await GetAccessTokenAsync(cancellationToken);

        using HttpRequestMessage request = CreateAuthorizedRequest(
            HttpMethod.Post,
            $"v2/payments/captures/{captureId}/refund",
            accessToken,
            new { });

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        await EnsurePayPalSuccessAsync(response, responseBody, "refund capture");
    }

    public async Task<string> AuthorizeOrderAsync(
        string paypalOrderId,
        CancellationToken cancellationToken = default)
    {
        string accessToken = await GetAccessTokenAsync(cancellationToken);

        using HttpRequestMessage request = CreateAuthorizedRequest(
            HttpMethod.Post,
            $"v2/checkout/orders/{paypalOrderId}/authorize",
            accessToken,
            new { });

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "PayPal authorization failed for order {PayPalOrderId}: {Response}",
                paypalOrderId,
                responseBody);

            throw new InvalidOperationException("PayPal authorization failed.");
        }

        using JsonDocument document = JsonDocument.Parse(responseBody);
        JsonElement authorizations = document.RootElement
            .GetProperty("purchase_units")[0]
            .GetProperty("payments")
            .GetProperty("authorizations");

        return authorizations[0]
            .GetProperty("id")
            .GetString()
            ?? throw new InvalidOperationException("PayPal authorization id was missing.");
    }

    private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        string clientId = _configuration["PayPal:ClientId"]?.Trim() ?? string.Empty;
        string clientSecret = _configuration["PayPal:ClientSecret"]?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
        {
            throw new InvalidOperationException(
                "PayPal:ClientId and PayPal:ClientSecret must be configured before PayPal checkout can be used.");
        }

        string basicCredentials = Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{clientId}:{clientSecret}"));

        using HttpRequestMessage request = new HttpRequestMessage(
            HttpMethod.Post,
            "v1/oauth2/token");

        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basicCredentials);
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials"
        });

        using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
        string responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("PayPal OAuth failed: {Response}", responseBody);
            throw new InvalidOperationException("PayPal authentication failed.");
        }

        using JsonDocument document = JsonDocument.Parse(responseBody);

        return document.RootElement
            .GetProperty("access_token")
            .GetString()
            ?? throw new InvalidOperationException("PayPal access token was missing.");
    }

    private static HttpRequestMessage CreateAuthorizedRequest(
        HttpMethod method,
        string relativeUrl,
        string accessToken,
        object body)
    {
        HttpRequestMessage request = new HttpRequestMessage(method, relativeUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Add("Prefer", "return=representation");
        request.Content = JsonContent.Create(body);
        return request;
    }

    private static string FormatAmount(string currencyCode, decimal amount)
    {
        string format = currencyCode.Equals("JPY", StringComparison.OrdinalIgnoreCase) ||
                        currencyCode.Equals("HUF", StringComparison.OrdinalIgnoreCase)
            ? "0"
            : "0.00";

        return amount.ToString(format, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static async Task EnsurePayPalSuccessAsync(
        HttpResponseMessage response,
        string responseBody,
        string operation)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        throw new InvalidOperationException(
            $"PayPal {operation} failed with HTTP {(int)response.StatusCode}: {responseBody}");
    }
}
