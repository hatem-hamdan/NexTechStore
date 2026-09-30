using Microsoft.EntityFrameworkCore;
using NexTechStoreBusiness.DTOs;
using NexTechStoreBusiness.Interfaces;
using NexTechStoreDataAccess.Context;
using NexTechStoreDataAccess.Entities;

namespace NexTechStoreBusiness.Services;

public class OrderService : IOrderService
{
    private readonly NexTechStoreDbContext _context;
    private readonly ILogger<OrderService> _logger;
    private readonly ICurrencyService _currencyService;

    public OrderService(
        NexTechStoreDbContext context,
        ILogger<OrderService> logger,
        ICurrencyService currencyService)
    {
        _context = context;
        _logger = logger;
        _currencyService = currencyService;
    }

    public async Task<OrderDto?> CreateAsync(int userId, CreateOrderDto dto)
    {
        string paymentMethod = dto.PaymentMethod.Trim();

        // PayPal has its own two-step payment flow. A local order must not be created
        // as paid/pending before PayPal actually approves and captures the payment.
        if (paymentMethod != "CashOnDelivery")
        {
            return null;
        }

        string countryCode = string.IsNullOrWhiteSpace(dto.CountryCode)
            ? "SA"
            : dto.CountryCode.Trim().ToUpperInvariant();

        string currencyCode = string.IsNullOrWhiteSpace(dto.CurrencyCode)
            ? _currencyService.GetCurrencyForCountry(countryCode)
            : dto.CurrencyCode.Trim().ToUpperInvariant();

        if (!_currencyService.IsSupportedCurrency(currencyCode))
        {
            return null;
        }

        List<int> productIds = dto.Items
            .Select(x => x.ProductId)
            .Distinct()
            .ToList();

        List<Product> products = await _context.Products
            .Where(x => productIds.Contains(x.Id) && x.IsActive)
            .ToListAsync();

        if (products.Count != productIds.Count)
        {
            return null;
        }

        StoreSetting? settings = await _context.StoreSettings
            .AsNoTracking()
            .FirstOrDefaultAsync();

        if (settings == null)
        {
            throw new InvalidOperationException("Store settings were not found.");
        }

        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            decimal subTotalSar = 0m;
            List<OrderItem> orderItems = new List<OrderItem>();

            foreach (CreateOrderItemDto requestedItem in dto.Items)
            {
                Product? product = products.FirstOrDefault(x => x.Id == requestedItem.ProductId);

                if (product == null)
                {
                    await transaction.RollbackAsync();
                    return null;
                }

                // Atomic stock decrement prevents the same last item from being sold twice.
                int affectedRows = await _context.Products
                    .Where(x => x.Id == product.Id && x.Stock >= requestedItem.Quantity)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.Stock, x => x.Stock - requestedItem.Quantity));

                if (affectedRows == 0)
                {
                    await transaction.RollbackAsync();
                    return null;
                }

                subTotalSar += product.Price * requestedItem.Quantity;

                orderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Price = product.Price,
                    Quantity = requestedItem.Quantity
                });
            }

            decimal shippingSar = settings.ShippingCost;

            if (settings.FreeShippingMinimum.HasValue &&
                subTotalSar >= settings.FreeShippingMinimum.Value)
            {
                shippingSar = 0m;
            }

            decimal totalSar = decimal.Round(
                subTotalSar + shippingSar,
                2,
                MidpointRounding.AwayFromZero);

            CurrencyQuoteResponseDto quote = await _currencyService.GetQuoteAsync(
                totalSar,
                currencyCode,
                countryCode);

            CurrencyQuoteResponseDto subTotalQuote = await _currencyService.GetQuoteAsync(
                subTotalSar,
                currencyCode,
                countryCode);

            CurrencyQuoteResponseDto shippingQuote = await _currencyService.GetQuoteAsync(
                shippingSar,
                currencyCode,
                countryCode);

            Order order = new Order
            {
                UserId = userId,
                CustomerName = dto.CustomerName.Trim(),
                Phone = dto.Phone.Trim(),
                CountryCode = countryCode,
                City = dto.City.Trim(),
                StateProvinceRegion = dto.StateProvinceRegion.Trim(),
                Address = dto.Address.Trim(),
                PostalCode = dto.PostalCode.Trim(),

                // SAR is the immutable accounting/source currency.
                SubTotal = decimal.Round(subTotalSar, 2),
                ShippingCost = decimal.Round(shippingSar, 2),
                Total = totalSar,

                // The converted values are the customer's display values at checkout.
                CurrencyCode = currencyCode,
                ExchangeRate = quote.ExchangeRate,
                ConvertedSubTotal = subTotalQuote.ConvertedAmount,
                ConvertedShippingCost = shippingQuote.ConvertedAmount,
                ConvertedTotal = quote.ConvertedAmount,

                PaymentMethod = paymentMethod,
                PaymentStatus = "Pending",
                OrderStatus = "Pending",
                CreatedAt = DateTime.UtcNow,
                Items = orderItems
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation(
                "Cash-on-delivery order {OrderId} was created by user {UserId}.",
                order.Id,
                userId);

            return await GetByIdAsync(order.Id);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<OrderDto>> GetMyOrdersAsync(int userId)
    {
        return await BuildOrderQuery()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<OrderDto?> GetMyOrderByIdAsync(int userId, int id)
    {
        return await BuildOrderQuery()
            .Where(x => x.UserId == userId && x.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> CancelAsync(int userId, int id)
    {
        Order? order = await _context.Orders
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

        if (order == null || order.OrderStatus != "Pending" || order.PaymentMethod == "PayPal")
        {
            return false;
        }

        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            foreach (OrderItem item in order.Items)
            {
                await _context.Products
                    .Where(x => x.Id == item.ProductId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.Stock, x => x.Stock + item.Quantity));
            }

            order.OrderStatus = "Cancelled";
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation("Order {OrderId} was cancelled by user {UserId}.", id, userId);

            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<List<OrderDto>> GetAllAsync()
    {
        return await BuildOrderQuery()
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<OrderDto?> GetByIdAsync(int id)
    {
        return await BuildOrderQuery()
            .Where(x => x.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> UpdateStatusAsync(int id, string status)
    {
        string[] allowedStatuses =
        {
            "Pending",
            "Confirmed",
            "Processing",
            "Shipped",
            "Delivered",
            "Cancelled"
        };

        if (!allowedStatuses.Contains(status))
        {
            return false;
        }

        Order? order = await _context.Orders
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (order == null)
        {
            return false;
        }

        if (order.OrderStatus == "Cancelled" || order.OrderStatus == "Delivered")
        {
            return false;
        }

        // A captured PayPal order cannot simply be cancelled because that would
        // restore stock without refunding the customer. Refund handling can be
        // added as a separate payment workflow later.
        if (status == "Cancelled" &&
            order.PaymentMethod == "PayPal" &&
            order.PaymentStatus == "Paid")
        {
            return false;
        }

        if (status == "Cancelled")
        {
            await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                foreach (OrderItem item in order.Items)
                {
                    await _context.Products
                        .Where(x => x.Id == item.ProductId)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.Stock, x => x.Stock + item.Quantity));
                }

                order.OrderStatus = status;
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        else
        {
            order.OrderStatus = status;
            await _context.SaveChangesAsync();
        }

        _logger.LogInformation("Order {OrderId} status changed to {Status}.", id, status);

        return true;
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
                CountryCode = x.CountryCode,
                City = x.City,
                StateProvinceRegion = x.StateProvinceRegion,
                Address = x.Address,
                PostalCode = x.PostalCode,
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
}
