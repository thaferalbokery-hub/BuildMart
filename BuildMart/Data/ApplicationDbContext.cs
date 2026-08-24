using BuildMart.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Data
{
    /// <summary>
    /// Entity Framework Core database context for BuildMart.
    /// All relationships (1:1, 1:N, M:N) are configured explicitly with the Fluent API
    /// inside <see cref="OnModelCreating"/>.
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Brand> Brands { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<ProductTag> ProductTags { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Wishlist> Wishlists { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // =================================================================
            // ApplicationUser
            // =================================================================
            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.FullName).IsRequired().HasMaxLength(120);
                entity.Property(u => u.Address).HasMaxLength(250);
                entity.HasIndex(u => u.FullName);
            });

            // =================================================================
            // ONE-TO-ONE : ApplicationUser 1:1 Cart
            // The unique index on Cart.ApplicationUserId is what turns this
            // into a true one-to-one relationship at the database level.
            // =================================================================
            builder.Entity<Cart>(entity =>
            {
                entity.HasKey(c => c.Id);

                entity.HasOne(c => c.ApplicationUser)
                      .WithOne(u => u.Cart)
                      .HasForeignKey<Cart>(c => c.ApplicationUserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(c => c.ApplicationUserId).IsUnique();
            });

            // =================================================================
            // Category  (ONE-TO-MANY : Category 1:N Products)
            // =================================================================
            builder.Entity<Category>(entity =>
            {
                entity.HasKey(c => c.Id);
                entity.Property(c => c.Name).IsRequired().HasMaxLength(100);
                entity.Property(c => c.Description).HasMaxLength(600);
                entity.Property(c => c.ImageUrl).HasMaxLength(300);
                entity.HasIndex(c => c.Name).IsUnique();

                entity.HasMany(c => c.Products)
                      .WithOne(p => p.Category)
                      .HasForeignKey(p => p.CategoryId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // =================================================================
            // Brand  (ONE-TO-MANY : Brand 1:N Products)
            // =================================================================
            builder.Entity<Brand>(entity =>
            {
                entity.HasKey(b => b.Id);
                entity.Property(b => b.Name).IsRequired().HasMaxLength(100);
                entity.Property(b => b.Description).HasMaxLength(600);
                entity.Property(b => b.LogoUrl).HasMaxLength(300);
                entity.HasIndex(b => b.Name).IsUnique();

                entity.HasMany(b => b.Products)
                      .WithOne(p => p.Brand)
                      .HasForeignKey(p => p.BrandId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // =================================================================
            // Product
            // =================================================================
            builder.Entity<Product>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.Property(p => p.Name).IsRequired().HasMaxLength(160);
                entity.Property(p => p.Description).IsRequired().HasMaxLength(2000);
                entity.Property(p => p.SKU).IsRequired().HasMaxLength(40);
                entity.Property(p => p.ImageUrl).HasMaxLength(300);

                entity.Property(p => p.Price).HasColumnType("decimal(18,2)");
                entity.Property(p => p.DiscountPrice).HasColumnType("decimal(18,2)");
                entity.Property(p => p.Weight).HasColumnType("decimal(18,2)");

                // Store the unit as readable text instead of an integer.
                entity.Property(p => p.Unit)
                      .HasConversion<string>()
                      .HasMaxLength(30)
                      .IsRequired();

                entity.HasIndex(p => p.SKU).IsUnique();
                entity.HasIndex(p => p.Name);
                entity.HasIndex(p => p.IsFeatured);
                entity.HasIndex(p => p.StockQuantity);

                // ONE-TO-MANY : Product 1:N ProductImages
                entity.HasMany(p => p.ProductImages)
                      .WithOne(i => i.Product)
                      .HasForeignKey(i => i.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);

                // ONE-TO-MANY : Product 1:N Reviews
                entity.HasMany(p => p.Reviews)
                      .WithOne(r => r.Product)
                      .HasForeignKey(r => r.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);

                // ONE-TO-MANY : Product 1:N CartItems
                entity.HasMany(p => p.CartItems)
                      .WithOne(ci => ci.Product)
                      .HasForeignKey(ci => ci.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);

                // ONE-TO-MANY : Product 1:N OrderItems (restricted, orders are historical records)
                entity.HasMany(p => p.OrderItems)
                      .WithOne(oi => oi.Product)
                      .HasForeignKey(oi => oi.ProductId)
                      .OnDelete(DeleteBehavior.Restrict);

                // ONE-TO-MANY : Product 1:N Wishlist entries
                entity.HasMany(p => p.WishlistItems)
                      .WithOne(w => w.Product)
                      .HasForeignKey(w => w.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // =================================================================
            // ProductImage
            // =================================================================
            builder.Entity<ProductImage>(entity =>
            {
                entity.HasKey(i => i.Id);
                entity.Property(i => i.ImageUrl).IsRequired().HasMaxLength(300);
                entity.HasIndex(i => i.ProductId);
            });

            // =================================================================
            // Tag
            // =================================================================
            builder.Entity<Tag>(entity =>
            {
                entity.HasKey(t => t.Id);
                entity.Property(t => t.Name).IsRequired().HasMaxLength(60);
                entity.HasIndex(t => t.Name).IsUnique();
            });

            // =================================================================
            // MANY-TO-MANY : Product M:N Tag through the ProductTag join entity.
            // Composite primary key (ProductId, TagId) also prevents duplicates.
            // =================================================================
            builder.Entity<ProductTag>(entity =>
            {
                entity.HasKey(pt => new { pt.ProductId, pt.TagId });

                entity.HasOne(pt => pt.Product)
                      .WithMany(p => p.ProductTags)
                      .HasForeignKey(pt => pt.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(pt => pt.Tag)
                      .WithMany(t => t.ProductTags)
                      .HasForeignKey(pt => pt.TagId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // =================================================================
            // CartItem  (ONE-TO-MANY : Cart 1:N CartItems)
            // =================================================================
            builder.Entity<CartItem>(entity =>
            {
                entity.HasKey(ci => ci.Id);
                entity.Property(ci => ci.UnitPrice).HasColumnType("decimal(18,2)");

                entity.HasOne(ci => ci.Cart)
                      .WithMany(c => c.CartItems)
                      .HasForeignKey(ci => ci.CartId)
                      .OnDelete(DeleteBehavior.Cascade);

                // One product may appear only once per cart; quantity is updated instead.
                entity.HasIndex(ci => new { ci.CartId, ci.ProductId }).IsUnique();
            });

            // =================================================================
            // Order  (ONE-TO-MANY : ApplicationUser 1:N Orders)
            // =================================================================
            builder.Entity<Order>(entity =>
            {
                entity.HasKey(o => o.Id);
                entity.Property(o => o.OrderNumber).HasMaxLength(30);
                entity.Property(o => o.CustomerName).IsRequired().HasMaxLength(120);
                entity.Property(o => o.ShippingAddress).IsRequired().HasMaxLength(300);
                entity.Property(o => o.PhoneNumber).IsRequired().HasMaxLength(30);
                entity.Property(o => o.Notes).HasMaxLength(500);
                entity.Property(o => o.TotalAmount).HasColumnType("decimal(18,2)");

                entity.Property(o => o.Status).HasConversion<string>().HasMaxLength(30);
                entity.Property(o => o.PaymentMethod).HasConversion<string>().HasMaxLength(30);
                entity.Property(o => o.PaymentStatus).HasConversion<string>().HasMaxLength(30);

                entity.HasIndex(o => o.OrderNumber).IsUnique();
                entity.HasIndex(o => o.OrderDate);
                entity.HasIndex(o => o.Status);

                entity.HasOne(o => o.ApplicationUser)
                      .WithMany(u => u.Orders)
                      .HasForeignKey(o => o.ApplicationUserId)
                      .OnDelete(DeleteBehavior.Restrict);

                // ONE-TO-MANY : Order 1:N OrderItems
                entity.HasMany(o => o.OrderItems)
                      .WithOne(oi => oi.Order)
                      .HasForeignKey(oi => oi.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // =================================================================
            // OrderItem
            // =================================================================
            builder.Entity<OrderItem>(entity =>
            {
                entity.HasKey(oi => oi.Id);
                entity.Property(oi => oi.ProductName).HasMaxLength(160);
                entity.Property(oi => oi.UnitPrice).HasColumnType("decimal(18,2)");
                entity.Property(oi => oi.TotalPrice).HasColumnType("decimal(18,2)");
                entity.HasIndex(oi => oi.OrderId);
            });

            // =================================================================
            // Review  (ONE-TO-MANY : ApplicationUser 1:N Reviews)
            // =================================================================
            builder.Entity<Review>(entity =>
            {
                entity.HasKey(r => r.Id);
                entity.Property(r => r.Comment).IsRequired().HasMaxLength(1000);

                entity.HasOne(r => r.ApplicationUser)
                      .WithMany(u => u.Reviews)
                      .HasForeignKey(r => r.ApplicationUserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(r => new { r.ProductId, r.IsApproved });
            });

            // =================================================================
            // Wishlist  (unique index prevents duplicate entries)
            // =================================================================
            builder.Entity<Wishlist>(entity =>
            {
                entity.HasKey(w => w.Id);

                entity.HasOne(w => w.ApplicationUser)
                      .WithMany(u => u.WishlistItems)
                      .HasForeignKey(w => w.ApplicationUserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(w => new { w.ApplicationUserId, w.ProductId }).IsUnique();
            });

            // =================================================================
            // Friendly Identity table names
            // =================================================================
            builder.Entity<ApplicationUser>().ToTable("Users");
            builder.Entity<Microsoft.AspNetCore.Identity.IdentityRole>().ToTable("Roles");
            builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserRole<string>>().ToTable("UserRoles");
            builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserClaim<string>>().ToTable("UserClaims");
            builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserLogin<string>>().ToTable("UserLogins");
            builder.Entity<Microsoft.AspNetCore.Identity.IdentityRoleClaim<string>>().ToTable("RoleClaims");
            builder.Entity<Microsoft.AspNetCore.Identity.IdentityUserToken<string>>().ToTable("UserTokens");
        }
    }
}