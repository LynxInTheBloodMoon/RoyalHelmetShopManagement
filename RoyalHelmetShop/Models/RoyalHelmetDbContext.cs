using Microsoft.AspNetCore.Identity.EntityFrameworkCore; // <--- Phải có dòng này
using Microsoft.EntityFrameworkCore;
using RoyalHelmetShop.Models;
using System;
using System.Collections.Generic;

namespace RoyalHelmetShop.Models;

// 1. SỬA LẠI KẾ THỪA: : IdentityDbContext<ApplicationUser>
public partial class RoyalHelmetDbContext : IdentityDbContext<ApplicationUser>
{
    public RoyalHelmetDbContext(DbContextOptions<RoyalHelmetDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Banner> Banners { get; set; }
    public virtual DbSet<Cart> Carts { get; set; }
    public virtual DbSet<CartItem> CartItems { get; set; }
    public virtual DbSet<Category> Categories { get; set; }
    public virtual DbSet<CustomerAddress> CustomerAddresses { get; set; }
    public virtual DbSet<Order> Orders { get; set; }
    public virtual DbSet<OrderItem> OrderItems { get; set; }
    public virtual DbSet<Payment> Payments { get; set; }
    public virtual DbSet<Product> Products { get; set; }
    public virtual DbSet<ProductImage> ProductImages { get; set; }
    public virtual DbSet<ProductVariant> ProductVariants { get; set; }
    public virtual DbSet<Promotion> Promotions { get; set; }
    public virtual DbSet<Review> Reviews { get; set; }
    public virtual DbSet<ReviewImage> ReviewImages { get; set; }
    public virtual DbSet<StockReceipt> StockReceipts { get; set; }
    public virtual DbSet<StockReceiptDetail> StockReceiptDetails { get; set; }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); 
        modelBuilder.UseCollation("Vietnamese_CI_AS");

  
        modelBuilder.Entity<Order>()
            .HasOne<ApplicationUser>()
            .WithMany(u => u.Orders)
            .HasForeignKey(o => o.UserId);

        modelBuilder.Entity<Cart>()
            .HasOne<ApplicationUser>()
            .WithMany(u => u.Carts)
            .HasForeignKey(c => c.UserId);

        modelBuilder.Entity<CustomerAddress>()
            .HasOne<ApplicationUser>()
            .WithMany(u => u.CustomerAddresses)
            .HasForeignKey(a => a.UserId);

        modelBuilder.Entity<Banner>(entity =>
        {
            entity.HasKey(e => e.BannerId).HasName("PK__Banners__32E86A31BAE6577B");
            entity.Property(e => e.BannerId).HasColumnName("BannerID");
            entity.Property(e => e.ImageUrl).HasMaxLength(500).HasColumnName("ImageURL");
            entity.Property(e => e.ImageUrlMobile).HasMaxLength(500).HasColumnName("ImageURL_Mobile");
            entity.Property(e => e.LinkUrl).HasMaxLength(500).HasColumnName("LinkURL");
        });

        modelBuilder.Entity<Cart>(entity =>
        {
            entity.HasKey(e => e.CartId).HasName("PK__Carts__51BCD7976795865D");
            entity.HasIndex(e => e.UserId, "IX_Carts_UserID");
            entity.Property(e => e.CartId).HasColumnName("CartID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.Property(e => e.SessionId).HasMaxLength(255).HasColumnName("SessionID");
            entity.Property(e => e.UserId).HasColumnName("UserID");
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.HasKey(e => e.CartItemId).HasName("PK__CartItem__488B0B2AFB26F1A9");
            entity.ToTable(tb => tb.HasTrigger("TRG_CartItems_ValidateStock")); // (Đã dùng Trigger mới ở bước 156)
            entity.HasIndex(e => e.CartId, "IX_CartItems_CartID");
            entity.HasIndex(e => new { e.CartId, e.VariantId }, "UQ_CartItems_Unique").IsUnique();
            entity.Property(e => e.CartItemId).HasColumnName("CartItemID");
            entity.Property(e => e.CartId).HasColumnName("CartID");
            entity.Property(e => e.Quantity).HasDefaultValue(1);
            entity.Property(e => e.VariantId).HasColumnName("VariantID");
            entity.HasOne(d => d.Cart).WithMany(p => p.CartItems).HasForeignKey(d => d.CartId).HasConstraintName("FK_CartItems_Carts");
            entity.HasOne(d => d.Variant).WithMany(p => p.CartItems).HasForeignKey(d => d.VariantId).HasConstraintName("FK_CartItems_Variants");
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.CategoryId).HasName("PK__Categori__19093A2BAD082E0B");
            entity.HasIndex(e => e.Slug, "UQ__Categori__BC7B5FB64EAA3C53").IsUnique();
            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.CategoryName).HasMaxLength(255);
            entity.Property(e => e.ParentCategoryId).HasColumnName("ParentCategoryID");
            entity.Property(e => e.Slug).HasMaxLength(255).IsUnicode(false);
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("ACTIVE");
            entity.HasOne(d => d.ParentCategory).WithMany(p => p.InverseParentCategory).HasForeignKey(d => d.ParentCategoryId).HasConstraintName("FK_Categories_Parent");
        });

        modelBuilder.Entity<CustomerAddress>(entity =>
        {
            entity.HasKey(e => e.AddressId).HasName("PK__Customer__091C2A1B0D7FBB88");
            entity.HasIndex(e => e.UserId, "UX_CustomerAddresses_Default").IsUnique().HasFilter("([IsDefaultShipping]=(1))");
            entity.Property(e => e.AddressId).HasColumnName("AddressID");
            entity.Property(e => e.District).HasMaxLength(255);
            entity.Property(e => e.FullAddress).HasMaxLength(255);
            entity.Property(e => e.Province).HasMaxLength(255);
            entity.Property(e => e.ReceiverName).HasMaxLength(255);
            entity.Property(e => e.ReceiverPhoneNumber).HasMaxLength(255);
            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.Ward).HasMaxLength(255);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.OrderId).HasName("PK__Orders__C3905BAF4D45346D");
            entity.HasIndex(e => e.UserId, "IX_Orders_UserID");
            entity.HasIndex(e => e.OrderCode, "UQ__Orders__999B522962948437").IsUnique();
            entity.Property(e => e.OrderId).HasColumnName("OrderID");
            entity.Property(e => e.OrderCode).HasMaxLength(50);
            entity.Property(e => e.OrderDate).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.Property(e => e.OrderStatus).HasMaxLength(50).HasDefaultValue("PENDING");
            entity.Property(e => e.ReceiverEmail).HasMaxLength(255);
            entity.Property(e => e.ReceiverName).HasMaxLength(255);
            entity.Property(e => e.ReceiverPhoneNumber).HasMaxLength(255);
            entity.Property(e => e.ShippingAddress).HasMaxLength(500);
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.UserId).HasColumnName("UserID");
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => e.OrderItemId).HasName("PK__OrderIte__57ED06A1D12B9315");
            entity.HasIndex(e => e.OrderId, "IX_OrderItems_OrderID");
            entity.Property(e => e.OrderItemId).HasColumnName("OrderItemID");
            entity.Property(e => e.LineTotal).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.OrderId).HasColumnName("OrderID");
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.VariantId).HasColumnName("VariantID");
            entity.HasOne(d => d.Order).WithMany(p => p.OrderItems).HasForeignKey(d => d.OrderId).HasConstraintName("FK_OrderItems_Orders");
            entity.HasOne(d => d.Variant).WithMany(p => p.OrderItems).HasForeignKey(d => d.VariantId).OnDelete(DeleteBehavior.ClientSetNull).HasConstraintName("FK_OrderItems_Variants");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.PaymentId).HasName("PK__Payments__9B556A58A2D866CA");
            entity.ToTable(tb => tb.HasTrigger("TRG_Payments_ValidateAmount"));
            entity.Property(e => e.PaymentId).HasColumnName("PaymentID");
            entity.Property(e => e.Amount).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.OrderId).HasColumnName("OrderID");
            entity.Property(e => e.PaymentDate).HasColumnType("datetime");
            entity.Property(e => e.PaymentMethod).HasMaxLength(255);
            entity.Property(e => e.PaymentStatus).HasMaxLength(50).HasDefaultValue("PENDING");
            entity.HasOne(d => d.Order).WithMany(p => p.Payments).HasForeignKey(d => d.OrderId).HasConstraintName("FK_Payments_Orders");
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.ProductId).HasName("PK__Products__B40CC6ED887B9116");
            entity.HasIndex(e => e.Slug, "UQ_Products_Slug").IsUnique(); 
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())").HasColumnType("datetime");
            entity.Property(e => e.ProductName).HasMaxLength(255);
            entity.Property(e => e.Slug).HasMaxLength(255).IsUnicode(false); 
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("ACTIVE");
            entity.HasOne(d => d.Category).WithMany(p => p.Products).HasForeignKey(d => d.CategoryId).HasConstraintName("FK_Products_Categories");
        });

        modelBuilder.Entity<ProductImage>(entity =>
        {
            entity.HasKey(e => e.ImageId).HasName("PK__ProductI__7516F4EC98B8A1D5");
            entity.Property(e => e.ImageId).HasColumnName("ImageID");
            entity.Property(e => e.ImageUrl).HasMaxLength(500).HasColumnName("ImageURL");
            entity.Property(e => e.VariantId).HasColumnName("VariantID");
            entity.HasOne(d => d.Variant).WithMany(p => p.ProductImages).HasForeignKey(d => d.VariantId).HasConstraintName("FK_ProductImages_Variants");
        });

        modelBuilder.Entity<ProductVariant>(entity =>
        {
            entity.HasKey(e => e.VariantId).HasName("PK__ProductV__0EA233E47CB67AA2");
            entity.HasIndex(e => e.ProductId, "IX_ProductVariants_ProductID");
            entity.HasIndex(e => e.Sku, "UQ__ProductV__CA1ECF0DBD786D36").IsUnique();
            entity.Property(e => e.VariantId).HasColumnName("VariantID");
            entity.Property(e => e.Color).HasMaxLength(100);
            entity.Property(e => e.ListPrice).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Price).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.ProductId).HasColumnName("ProductID");
            entity.Property(e => e.Size).HasMaxLength(50);
            entity.Property(e => e.Sku).HasMaxLength(255).HasColumnName("SKU");
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("ACTIVE"); 
            entity.HasOne(d => d.Product).WithMany(p => p.ProductVariants).HasForeignKey(d => d.ProductId).HasConstraintName("FK_ProductVariants_Products");
        });

        modelBuilder.Entity<Promotion>(entity =>
        {
            entity.HasKey(e => e.PromotionId).HasName("PK__Promotio__52C42F2F0274AA13");
            entity.HasIndex(e => e.PromoCode, "UQ__Promotio__32DBED3541CB550A").IsUnique();
            entity.Property(e => e.PromotionId).HasColumnName("PromotionID");
            entity.Property(e => e.EndDate).HasColumnType("datetime");
            entity.Property(e => e.PromoCode).HasMaxLength(255);
            entity.Property(e => e.PromotionType).HasMaxLength(50);
            entity.Property(e => e.StartDate).HasColumnType("datetime");
            entity.Property(e => e.Value).HasColumnType("decimal(10, 2)");
        });

        modelBuilder.Entity<StockReceiptDetail>(entity =>
        {
            // Định nghĩa kiểu dữ liệu cho Giá nhập (18 số, 2 số lẻ)
            entity.Property(e => e.ImportPrice)
                  .HasColumnType("decimal(18, 2)");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}