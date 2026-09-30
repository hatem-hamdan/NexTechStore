using Microsoft.EntityFrameworkCore;
using NexTechStoreDataAccess.Entities;

namespace NexTechStoreDataAccess.Context;

public class NexTechStoreDbContext : DbContext
{
    public NexTechStoreDbContext(DbContextOptions<NexTechStoreDbContext> options)
        : base(options)
    {
    }

    public DbSet<Role> Roles { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<PaymentSession> PaymentSessions { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<ProductImage> ProductImages { get; set; }
    public DbSet<Address> Addresses { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<Review> Reviews { get; set; }
    public DbSet<StoreSetting> StoreSettings { get; set; }
    public DbSet<HomeBanner> HomeBanners { get; set; }
    public DbSet<FeaturedBanner> FeaturedBanners { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(50).IsRequired();
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(255).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PasswordHash).HasMaxLength(500);
            entity.Property(x => x.GoogleId).HasMaxLength(255);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(x => x.Email).IsUnique();
            entity.HasIndex(x => x.GoogleId).IsUnique().HasFilter("[GoogleId] IS NOT NULL");

            entity.HasOne(x => x.Role)
                .WithMany(x => x.Users)
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshTokens");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Token).HasMaxLength(500).IsRequired();
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => x.Token).IsUnique();

            entity.HasOne(x => x.User)
                .WithMany(x => x.RefreshTokens)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Price).HasPrecision(18, 2);
            entity.Property(x => x.OldPrice).HasPrecision(18, 2);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(x => x.Name);

            entity.HasOne(x => x.Category)
                .WithMany(x => x.Products)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductImage>(entity =>
        {
            entity.ToTable("ProductImages");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ImageUrl).HasMaxLength(1000).IsRequired();

            entity.HasOne(x => x.Product)
                .WithMany(x => x.Images)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Address>(entity =>
        {
            entity.ToTable("Addresses");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.PhoneNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.CountryCode).HasMaxLength(2).IsRequired();
            entity.Property(x => x.City).HasMaxLength(100).IsRequired();
            entity.Property(x => x.StateProvinceRegion).HasMaxLength(150).IsRequired();
            // اسم العمود في قاعدة البيانات هو Address وليس AddressLine
            entity.Property(x => x.AddressLine)
                .HasColumnName("Address")
                .HasMaxLength(500)
                .IsRequired();
            entity.Property(x => x.PostalCode).HasMaxLength(60).IsRequired();

            entity.HasOne(x => x.User)
                .WithMany(x => x.Addresses)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.CustomerName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30).IsRequired();
            entity.Property(x => x.City).HasMaxLength(100).IsRequired();
            entity.Property(x => x.StateProvinceRegion).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Address).HasMaxLength(500).IsRequired();
            entity.Property(x => x.PostalCode).HasMaxLength(60).IsRequired();

            entity.Property(x => x.SubTotal).HasPrecision(18, 2);
            entity.Property(x => x.ShippingCost).HasPrecision(18, 2);
            entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.ExchangeRate).HasPrecision(18, 8);
            entity.Property(x => x.ConvertedSubTotal).HasPrecision(18, 2);
            entity.Property(x => x.ConvertedShippingCost).HasPrecision(18, 2);
            entity.Property(x => x.ConvertedTotal).HasPrecision(18, 2);
            entity.Property(x => x.PaymentMethod).HasMaxLength(50).IsRequired();
            entity.Property(x => x.PaymentStatus).HasMaxLength(50).IsRequired();
            entity.Property(x => x.OrderStatus).HasMaxLength(50).IsRequired();
            entity.Property(x => x.PayPalOrderId).HasMaxLength(100);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(x => x.User)
                .WithMany(x => x.Orders)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("OrderItems");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Price).HasPrecision(18, 2);

            entity.HasOne(x => x.Order)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Product)
                .WithMany(x => x.OrderItems)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.ToTable("Reviews");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Comment).HasMaxLength(1000);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(x => new { x.ProductId, x.UserId }).IsUnique();

            entity.HasOne(x => x.Product)
                .WithMany(x => x.Reviews)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.User)
                .WithMany(x => x.Reviews)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StoreSetting>(entity =>
        {
            entity.ToTable("StoreSettings");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ShippingCost).HasPrecision(18, 2);
            entity.Property(x => x.FreeShippingMinimum).HasPrecision(18, 2);
        });

        modelBuilder.Entity<PaymentSession>(entity =>
        {
            entity.ToTable("PaymentSessions");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.ItemsJson).IsRequired();
            entity.Property(x => x.PayPalOrderId).HasMaxLength(100);
            entity.Property(x => x.PayPalAuthorizationId).HasMaxLength(100);
            entity.Property(x => x.CustomerName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30).IsRequired();
            entity.Property(x => x.CountryCode).HasMaxLength(2).IsRequired();
            entity.Property(x => x.City).HasMaxLength(100).IsRequired();
            entity.Property(x => x.StateProvinceRegion).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Address).HasMaxLength(500).IsRequired();
            entity.Property(x => x.PostalCode).HasMaxLength(60).IsRequired();
            entity.Property(x => x.BaseSubTotalSar).HasPrecision(18, 2);
            entity.Property(x => x.BaseShippingCostSar).HasPrecision(18, 2);
            entity.Property(x => x.BaseTotalSar).HasPrecision(18, 2);
            entity.Property(x => x.DisplayCurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.DisplayExchangeRate).HasPrecision(18, 8);
            entity.Property(x => x.DisplayTotal).HasPrecision(18, 2);
            entity.Property(x => x.PaymentCurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(x => x.PaymentExchangeRate).HasPrecision(18, 8);
            entity.Property(x => x.PaymentAmount).HasPrecision(18, 2);
            entity.Property(x => x.Status).HasMaxLength(30).IsRequired();
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(x => x.PayPalOrderId).IsUnique().HasFilter("[PayPalOrderId] IS NOT NULL");
            entity.HasIndex(x => new { x.UserId, x.Status });

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<HomeBanner>(entity =>
        {
            entity.ToTable("HomeBanners");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Badge).HasMaxLength(100);
            entity.Property(x => x.Title).HasMaxLength(250).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.ButtonText).HasMaxLength(100);
            entity.Property(x => x.ButtonLink).HasMaxLength(500);
            entity.Property(x => x.BackgroundType).HasMaxLength(30).IsRequired();
            entity.Property(x => x.BackgroundColor).HasMaxLength(50);
            entity.Property(x => x.GradientColor1).HasMaxLength(50);
            entity.Property(x => x.GradientColor2).HasMaxLength(50);
            entity.Property(x => x.BackgroundImageUrl).HasMaxLength(1000);
            entity.Property(x => x.TitleColor).HasMaxLength(50);
            entity.Property(x => x.TextColor).HasMaxLength(50);
            entity.Property(x => x.ButtonColor).HasMaxLength(50);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<FeaturedBanner>(entity =>
        {
            entity.ToTable("FeaturedBanners");
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Badge).HasMaxLength(100);
            entity.Property(x => x.Title).HasMaxLength(250).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.BackgroundColor).HasMaxLength(50);
            entity.Property(x => x.BorderColor).HasMaxLength(50);
            entity.Property(x => x.TitleColor).HasMaxLength(50);
            entity.Property(x => x.TextColor).HasMaxLength(50);
            entity.Property(x => x.ButtonColor).HasMaxLength(50);
            entity.Property(x => x.ButtonTextColor).HasMaxLength(50);
            entity.Property(x => x.ImageUrl).HasMaxLength(1000);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(x => x.Product)
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
