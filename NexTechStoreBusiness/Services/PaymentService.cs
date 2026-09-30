using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;
using NexTechStoreDataAccess.Context;
using NexTechStoreDataAccess.Entities;

namespace NexTechStoreBusiness.Services;

public class PaymentService : IPaymentService
{
    private readonly NexTechStoreDbContext _context;
    private readonly ICurrencyService _currencyService;
    private readonly IPayPalService _payPalService;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        NexTechStoreDbContext context,
        ICurrencyService currencyService,
        IPayPalService payPalService,
        ILogger<PaymentService> logger)
    {
        _context = context;
        _currencyService = currencyService;
        _payPalService = payPalService;
        _logger = logger;
    }

    public async Task<CreatePayPalOrderResponseDto?> CreatePayPalOrderAsync(
        int userId,
        CreatePayPalOrderDto dto,
        CancellationToken cancellationToken = default)
    {
        if (dto.Items.Count == 0)
        {
            return null;
        }

        string countryCode = NormalizeCountryCode(dto.CountryCode);

        // PayPal is only available to foreign customers. Saudi customers use
        // the store's local payment flow and must not be able to create a PayPal order.
        if (!_currencyService.IsPayPalAvailableForCountry(countryCode))
        {
            return null;
        }

        // PayPal checkout must use the same currency and amount that the customer
        // sees for this payment flow. Therefore we do not allow a manual currency
        // choice to change the PayPal currency. Canada uses CAD; every other
        // foreign customer uses USD.
        string displayCurrency = _currencyService.GetPayPalCurrencyForCountry(countryCode);

        if (!_currencyService.IsSupportedCurrency(displayCurrency))
        {
            return null;
        }

        List<int> productIds = dto.Items
            .Select(x => x.ProductId)
            .Distinct()
            .ToList();

        List<Product> products = await _context.Products
            .Where(x => productIds.Contains(x.Id) && x.IsActive)
            .ToListAsync(cancellationToken);

        if (products.Count != productIds.Count)
        {
            return null;
        }

        StoreSetting? settings = await _context.StoreSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        if (settings == null)
        {
            throw new InvalidOperationException("Store settings were not found.");
        }

        decimal subTotalSar = 0m;
        List<PaymentLineItem> lineItems = new();

        foreach (CreateOrderItemDto requestedItem in dto.Items)
        {
            Product? product = products.FirstOrDefault(x => x.Id == requestedItem.ProductId);

            if (product == null || product.Stock < requestedItem.Quantity)
            {
                return null;
            }

            decimal itemTotal = product.Price * requestedItem.Quantity;
            subTotalSar += itemTotal;

            lineItems.Add(new PaymentLineItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPriceSar = product.Price,
                Quantity = requestedItem.Quantity
            });
        }

        decimal shippingSar = settings.ShippingCost;

        if (settings.FreeShippingMinimum.HasValue &&
            subTotalSar >= settings.FreeShippingMinimum.Value)
        {
            shippingSar = 0m;
        }

        decimal totalSar = decimal.Round(subTotalSar + shippingSar, 2, MidpointRounding.AwayFromZero);

        CurrencyQuoteResponseDto displayQuote = await _currencyService.GetQuoteAsync(
            totalSar,
            displayCurrency,
            countryCode);

        // The PayPal payment currency is the same as the checkout display currency.
        // This guarantees that the amount shown by the store is the same amount sent
        // to PayPal.
        string paypalCurrency = displayCurrency;

        if (!_currencyService.IsPayPalCurrency(paypalCurrency))
        {
            throw new InvalidOperationException(
                $"PayPal currency '{paypalCurrency}' is not enabled for this store.");
        }

        CurrencyQuoteResponseDto paymentQuote = displayQuote;

        PaymentSession session = new PaymentSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ItemsJson = JsonSerializer.Serialize(lineItems),
            CustomerName = dto.CustomerName.Trim(),
            Phone = dto.Phone.Trim(),
            CountryCode = countryCode,
            City = dto.City.Trim(),
            StateProvinceRegion = dto.StateProvinceRegion.Trim(),
            Address = dto.Address.Trim(),
            PostalCode = dto.PostalCode.Trim(),
            BaseSubTotalSar = decimal.Round(subTotalSar, 2),
            BaseShippingCostSar = decimal.Round(shippingSar, 2),
            BaseTotalSar = totalSar,
            DisplayCurrencyCode = displayCurrency,
            DisplayExchangeRate = displayQuote.ExchangeRate,
            DisplayTotal = displayQuote.ConvertedAmount,
            PaymentCurrencyCode = paypalCurrency,
            PaymentExchangeRate = paymentQuote.ExchangeRate,
            PaymentAmount = paymentQuote.ConvertedAmount,
            Status = "Created",
            ExpiresAt = DateTime.UtcNow.AddMinutes(20),
            CreatedAt = DateTime.UtcNow
        };

        _context.PaymentSessions.Add(session);
        await _context.SaveChangesAsync(cancellationToken);

        try
        {
            PayPalCreateResult paypalResult = await _payPalService.CreateOrderAsync(
                paypalCurrency,
                paymentQuote.ConvertedAmount,
                session.Id.ToString("N"),
                new PayPalShippingInfo(
                    session.CustomerName,
                    session.Address,
                    session.City,
                    session.StateProvinceRegion,
                    session.PostalCode,
                    session.CountryCode),
                cancellationToken);

            session.PayPalOrderId = paypalResult.OrderId;
            await _context.SaveChangesAsync(cancellationToken);

            return new CreatePayPalOrderResponseDto
            {
                PayPalOrderId = paypalResult.OrderId,
                PaymentCurrencyCode = paypalCurrency,
                PaymentAmount = paymentQuote.ConvertedAmount,
                DisplayCurrencyCode = displayCurrency,
                DisplayAmount = displayQuote.ConvertedAmount,
                BaseTotalSar = totalSar,
                DisplayExchangeRate = displayQuote.ExchangeRate,
                PaymentSessionId = session.Id
            };
        }
        catch
        {
            session.Status = "Failed";
            await _context.SaveChangesAsync(cancellationToken);
            throw;
        }
    }

    public async Task<CapturePayPalOrderResponseDto?> CapturePayPalOrderAsync(
        int userId,
        string paypalOrderId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(paypalOrderId))
        {
            return null;
        }

        PaymentSession? session = await _context.PaymentSessions
            .FirstOrDefaultAsync(
                x => x.PayPalOrderId == paypalOrderId && x.UserId == userId,
                cancellationToken);

        if (session == null || session.Status != "Created")
        {
            return null;
        }

        if (session.ExpiresAt <= DateTime.UtcNow)
        {
            session.Status = "Expired";
            await _context.SaveChangesAsync(cancellationToken);
            return null;
        }

        List<PaymentLineItem>? lineItems = JsonSerializer.Deserialize<List<PaymentLineItem>>(session.ItemsJson);

        if (lineItems == null || lineItems.Count == 0)
        {
            return null;
        }

        // Authorize only after the server has rechecked that the cart still matches
        // the price snapshot and that enough stock exists.
        List<int> productIds = lineItems.Select(x => x.ProductId).Distinct().ToList();
        List<Product> products = await _context.Products
            .Where(x => productIds.Contains(x.Id) && x.IsActive)
            .ToListAsync(cancellationToken);

        if (products.Count != productIds.Count)
        {
            return null;
        }

        foreach (PaymentLineItem lineItem in lineItems)
        {
            Product? product = products.FirstOrDefault(x => x.Id == lineItem.ProductId);

            if (product == null ||
                product.Stock < lineItem.Quantity ||
                product.Price != lineItem.UnitPriceSar)
            {
                return null;
            }
        }

        string authorizationId;

        if (string.IsNullOrWhiteSpace(session.PayPalAuthorizationId))
        {
            authorizationId = await _payPalService.AuthorizeOrderAsync(
                paypalOrderId,
                cancellationToken);

            session.PayPalAuthorizationId = authorizationId;
            await _context.SaveChangesAsync(cancellationToken);
        }
        else
        {
            authorizationId = session.PayPalAuthorizationId;
        }

        string? captureId = null;

        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Recheck stock atomically after PayPal authorization. If another customer
            // bought the last item meanwhile, no capture will occur.
            foreach (PaymentLineItem lineItem in lineItems)
            {
                int affectedRows = await _context.Products
                    .Where(x => x.Id == lineItem.ProductId && x.IsActive && x.Stock >= lineItem.Quantity)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            x => x.Stock,
                            x => x.Stock - lineItem.Quantity),
                        cancellationToken);

                if (affectedRows == 0)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    await _payPalService.VoidAuthorizationAsync(authorizationId, CancellationToken.None);
                    return null;
                }
            }

            List<OrderItem> orderItems = lineItems.Select(x => new OrderItem
            {
                ProductId = x.ProductId,
                ProductName = x.ProductName,
                Price = x.UnitPriceSar,
                Quantity = x.Quantity
            }).ToList();

            Order order = new Order
            {
                UserId = userId,
                CustomerName = session.CustomerName,
                Phone = session.Phone,
                CountryCode = session.CountryCode,
                City = session.City,
                StateProvinceRegion = session.StateProvinceRegion,
                Address = session.Address,
                PostalCode = session.PostalCode,
                SubTotal = session.BaseSubTotalSar,
                ShippingCost = session.BaseShippingCostSar,
                Total = session.BaseTotalSar,
                CurrencyCode = session.DisplayCurrencyCode,
                ExchangeRate = session.DisplayExchangeRate,
                ConvertedSubTotal = decimal.Round(
                    session.BaseSubTotalSar * session.DisplayExchangeRate,
                    2,
                    MidpointRounding.AwayFromZero),
                ConvertedShippingCost = decimal.Round(
                    session.BaseShippingCostSar * session.DisplayExchangeRate,
                    2,
                    MidpointRounding.AwayFromZero),
                ConvertedTotal = session.DisplayTotal,
                PaymentMethod = "PayPal",
                PaymentStatus = "Authorized",
                OrderStatus = "Pending",
                PayPalOrderId = paypalOrderId,
                CreatedAt = DateTime.UtcNow,
                Items = orderItems
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync(cancellationToken);

            // Capture the authorized payment only after inventory and the local order
            // have been prepared successfully.
            captureId = await _payPalService.CaptureAuthorizationAsync(
                authorizationId,
                cancellationToken);

            order.PaymentStatus = "Paid";
            session.Status = "Captured";
            session.CapturedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "PayPal order {PayPalOrderId} was captured and local order {OrderId} was created for user {UserId}.",
                paypalOrderId,
                order.Id,
                userId);

            return new CapturePayPalOrderResponseDto
            {
                PayPalOrderId = paypalOrderId,
                PayPalStatus = "COMPLETED",
                Order = await BuildOrderQuery().FirstOrDefaultAsync(x => x.Id == order.Id, cancellationToken)
            };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);

            // If authorization succeeded but capture failed, release the customer's hold.
            try
            {
                if (!string.IsNullOrWhiteSpace(captureId))
                {
                    // If PayPal was already captured but the local transaction failed,
                    // refund the capture so the customer is not charged without an order.
                    await _payPalService.RefundCaptureAsync(captureId, CancellationToken.None);
                }
                else
                {
                    await _payPalService.VoidAuthorizationAsync(authorizationId, CancellationToken.None);
                }
            }
            catch (Exception paymentCompensationException)
            {
                _logger.LogError(
                    paymentCompensationException,
                    "Failed to compensate PayPal payment {AuthorizationId} after a checkout failure.",
                    authorizationId);
            }

            throw;
        }
    }

    private IQueryable<OrderDto> BuildOrderQuery()
    {
        return _context.Orders
            .AsNoTracking()
            .Select(x => new OrderDto
            {
                Id = x.Id,
                UserId = x.UserId,
                CustomerName = x.CustomerName,
                Phone = x.Phone,
                City = x.City,
                Address = x.Address,
                SubTotal = x.SubTotal,
                ShippingCost = x.ShippingCost,
                Total = x.Total,
                CurrencyCode = x.CurrencyCode,
                ExchangeRate = x.ExchangeRate,
                ConvertedSubTotal = x.ConvertedSubTotal,
                ConvertedShippingCost = x.ConvertedShippingCost,
                ConvertedTotal = x.ConvertedTotal,
                PaymentMethod = x.PaymentMethod,
                PaymentStatus = x.PaymentStatus,
                OrderStatus = x.OrderStatus,
                PayPalOrderId = x.PayPalOrderId,
                CreatedAt = x.CreatedAt,
                Items = x.Items
                    .OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto
                    {
                        ProductId = i.ProductId,
                        ProductName = i.ProductName,
                        Price = i.Price,
                        Quantity = i.Quantity
                    })
                    .ToList()
            });
    }

    private static string NormalizeCountryCode(string? countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            return "SA";
        }

        return countryCode.Trim().ToUpperInvariant();
    }

    private sealed class PaymentLineItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal UnitPriceSar { get; set; }
        public int Quantity { get; set; }
    }
}
