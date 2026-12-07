using Microsoft.EntityFrameworkCore;
using OrderService.Api.Domain;

namespace OrderService.Api.Data
{
    public class OrderDbContext : DbContext
    {
        public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options) { }

        public DbSet<Order> Orders => Set<Order>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Order>(entity =>
            {
                entity.HasKey(o => o.Id);
                entity.Property(o => o.UserId).IsRequired();

                // Simpan enum sebagai string agar mudah dibaca langsung dari database.
                entity.Property(o => o.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

                // TotalAmount adalah computed property (Subtotal semua item) — tidak disimpan.
                entity.Ignore(o => o.TotalAmount);

                // _items adalah field private — EF Core diberi tahu memakai field ini
                // langsung, bukan lewat property publik (karena Items cuma IReadOnlyCollection).
                entity.HasMany(o => o.Items)
                    .WithOne()
                    .HasForeignKey("OrderId")
                    .OnDelete(DeleteBehavior.Cascade);

                entity.Metadata.FindNavigation(nameof(Order.Items))!
                    .SetPropertyAccessMode(PropertyAccessMode.Field);

                entity.Property(o => o.Version).IsRowVersion();
            });

            modelBuilder.Entity<OrderItem>(entity =>
            {
                entity.HasKey(i => i.Id);
                entity.Property(i => i.ProductId).IsRequired();
                entity.Property(i => i.ProductName).IsRequired().HasMaxLength(200);
                entity.Property(i => i.UnitPrice).HasColumnType("numeric(18,2)");
                entity.Property(i => i.Quantity).IsRequired();
                entity.Ignore(i => i.Subtotal);
            });
        }
    }
}
