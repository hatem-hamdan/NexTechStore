using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;

namespace NexTechStoreBusiness.Services;

public class CurrencyService : ICurrencyService
{
    private const string BaseCurrency = "SAR";

    // These are the storefront currencies we expose in the first version.
    // More currencies can be added later without changing product prices.
    private static readonly Dictionary<string, string> CurrencyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SAR"] = "Saudi Riyal",
        ["USD"] = "US Dollar",
        ["AED"] = "UAE Dirham",
        ["GBP"] = "British Pound",
        ["EUR"] = "Euro",
        ["CAD"] = "Canadian Dollar",
        ["AUD"] = "Australian Dollar",
        ["JPY"] = "Japanese Yen",
        ["CHF"] = "Swiss Franc",
        ["KWD"] = "Kuwaiti Dinar",
        ["QAR"] = "Qatari Riyal",
        ["BHD"] = "Bahraini Dinar",
        ["OMR"] = "Omani Rial"
    };

    // PayPal is intentionally limited to the two currencies used by this store.
    // Canada is paid in CAD, while all other foreign customers use USD.
    private static readonly HashSet<string> PayPalCurrencies = new(StringComparer.OrdinalIgnoreCase)
    {
        "USD",
        "CAD"
    };

    private static readonly Dictionary<string, string> CountryCurrencies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SA"] = "SAR",
        ["AE"] = "AED",
        ["US"] = "USD",
        ["GB"] = "GBP",
        ["CA"] = "CAD",
        ["AU"] = "AUD",
        ["JP"] = "JPY",
        ["CH"] = "CHF",
        ["KW"] = "KWD",
        ["QA"] = "QAR",
        ["BH"] = "BHD",
        ["OM"] = "OMR",
        ["DE"] = "EUR",
        ["FR"] = "EUR",
        ["IT"] = "EUR",
        ["ES"] = "EUR",
        ["NL"] = "EUR",
        ["BE"] = "EUR",
        ["AT"] = "EUR",
        ["IE"] = "EUR",
        ["PT"] = "EUR",
        ["FI"] = "EUR",
        ["GR"] = "EUR"
    };

    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;

    public CurrencyService(HttpClient httpClient, IMemoryCache cache)
    {
        _httpClient = httpClient;
        _cache = cache;
    }

    public string GetCurrencyForCountry(string? countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            return BaseCurrency;
        }

        string normalizedCountry = countryCode.Trim().ToUpperInvariant();

        // Saudi Arabia uses SAR. For a country that is not explicitly mapped,
        // USD is the safe foreign-customer fallback.
        return CountryCurrencies.TryGetValue(normalizedCountry, out string? currency)
            ? currency
            : "USD";
    }

    public bool IsSupportedCurrency(string currencyCode)
    {
        return !string.IsNullOrWhiteSpace(currencyCode) &&
               CurrencyNames.ContainsKey(currencyCode.Trim().ToUpperInvariant());
    }

    public bool IsPayPalCurrency(string currencyCode)
    {
        return !string.IsNullOrWhiteSpace(currencyCode) &&
               PayPalCurrencies.Contains(currencyCode.Trim().ToUpperInvariant());
    }

    public bool IsPayPalAvailableForCountry(string? countryCode)
    {
        // Saudi customers use the local payment flow, not PayPal.
        // Every non-Saudi customer is considered a foreign customer.
        return !string.Equals(
            string.IsNullOrWhiteSpace(countryCode) ? "SA" : countryCode.Trim(),
            "SA",
            StringComparison.OrdinalIgnoreCase);
    }

    public string GetPayPalCurrencyForCountry(string? countryCode)
    {
        string normalizedCountry = string.IsNullOrWhiteSpace(countryCode)
            ? "SA"
            : countryCode.Trim().ToUpperInvariant();

        // Canada is the only foreign country that uses CAD in PayPal.
        if (normalizedCountry == "CA")
        {
            return "CAD";
        }

        // All other foreign customers use USD.
        return "USD";
    }

    public async Task<CurrencyQuoteResponseDto> GetQuoteAsync(
        decimal amountSar,
        string currencyCode,
        string? countryCode = null)
    {
        if (amountSar < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountSar));
        }

        string targetCurrency = string.IsNullOrWhiteSpace(currencyCode)
            ? GetCurrencyForCountry(countryCode)
            : currencyCode.Trim().ToUpperInvariant();

        if (!IsSupportedCurrency(targetCurrency))
        {
            throw new ArgumentException($"Currency '{targetCurrency}' is not supported.", nameof(currencyCode));
        }

        if (targetCurrency == BaseCurrency)
        {
            return new CurrencyQuoteResponseDto
            {
                CountryCode = string.IsNullOrWhiteSpace(countryCode)
                    ? "SA"
                    : countryCode.Trim().ToUpperInvariant(),
                CurrencyCode = BaseCurrency,
                ExchangeRate = 1m,
                BaseAmountSar = decimal.Round(amountSar, 2),
                ConvertedAmount = decimal.Round(amountSar, 2),
                RateDate = DateTime.UtcNow.Date
            };
        }

        FrankfurterRate rate = await GetRateAsync(BaseCurrency, targetCurrency);
        decimal convertedAmount = decimal.Round(
            amountSar * rate.Rate,
            GetCurrencyDecimalPlaces(targetCurrency),
            MidpointRounding.AwayFromZero);

        return new CurrencyQuoteResponseDto
        {
            CountryCode = string.IsNullOrWhiteSpace(countryCode)
                ? "SA"
                : countryCode.Trim().ToUpperInvariant(),
            CurrencyCode = targetCurrency,
            ExchangeRate = rate.Rate,
            BaseAmountSar = decimal.Round(amountSar, 2),
            ConvertedAmount = convertedAmount,
            RateDate = rate.Date
        };
    }

    public Task<List<CurrencyOptionDto>> GetOptionsAsync()
    {
        List<CurrencyOptionDto> options = CurrencyNames
            .OrderBy(x => x.Key == BaseCurrency ? 0 : 1)
            .ThenBy(x => x.Key)
            .Select(x => new CurrencyOptionDto
            {
                CurrencyCode = x.Key,
                Name = x.Value
            })
            .ToList();

        return Task.FromResult(options);
    }

    private async Task<FrankfurterRate> GetRateAsync(string baseCurrency, string quoteCurrency)
    {
        string cacheKey = $"fx:{baseCurrency}:{quoteCurrency}";

        if (_cache.TryGetValue(cacheKey, out FrankfurterRate? cachedRate) && cachedRate != null)
        {
            return cachedRate;
        }

        using HttpResponseMessage response = await _httpClient.GetAsync(
            $"v2/rate/{baseCurrency}/{quoteCurrency}");

        response.EnsureSuccessStatusCode();

        await using Stream responseStream = await response.Content.ReadAsStreamAsync();

        FrankfurterRate? rate = await JsonSerializer.DeserializeAsync<FrankfurterRate>(
            responseStream,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        if (rate == null || rate.Rate <= 0)
        {
            throw new InvalidOperationException(
                $"Frankfurter did not return a valid rate for {baseCurrency}/{quoteCurrency}.");
        }

        // Frankfurter publishes reference rates daily, so a short cache avoids
        // calling the public API for every product/card render or checkout step.
        _cache.Set(cacheKey, rate, TimeSpan.FromHours(12));

        return rate;
    }

    private static int GetCurrencyDecimalPlaces(string currencyCode)
    {
        // JPY is a zero-decimal currency. The other storefront currencies use 2.
        return currencyCode.Equals("JPY", StringComparison.OrdinalIgnoreCase) ? 0 : 2;
    }

    private sealed class FrankfurterRate
    {
        public DateTime Date { get; set; }
        public string Base { get; set; } = string.Empty;
        public string Quote { get; set; } = string.Empty;
        public decimal Rate { get; set; }
    }
}
