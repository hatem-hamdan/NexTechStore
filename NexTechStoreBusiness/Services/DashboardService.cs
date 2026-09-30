using Microsoft.EntityFrameworkCore;
using NexTechStoreBusiness.Interfaces;
using NexTechStoreDataAccess.Context;

namespace NexTechStoreBusiness.Services;

public class DashboardService : IDashboardService
{
    private readonly NexTechStoreDbContext _context;

    public DashboardService(NexTechStoreDbContext context)
    {
        _context = context;
    }

    public async Task<object> GetDashboardAsync()
    {
        int users = await _context.Users
            .AsNoTracking()
            .CountAsync();

        int products = await _context.Products
            .AsNoTracking()
            .CountAsync(x => x.IsActive);

        int orders = await _context.Orders
            .AsNoTracking()
            .CountAsync();

        decimal sales = await _context.Orders
            .AsNoTracking()
            .Where(x => x.OrderStatus != "Cancelled")
            .Select(x => (decimal?)x.Total)
            .SumAsync() ?? 0;

        int lowStockProducts = await _context.Products
            .AsNoTracking()
            .CountAsync(x => x.IsActive && x.Stock <= 5);

        return new
        {
            Users = users,
            Products = products,
            Orders = orders,
            Sales = sales,
            LowStockProducts = lowStockProducts
        };
    }
}
