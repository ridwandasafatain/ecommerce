using InventoryService.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryService.Api.Domain
{
    public class InventoryDbContext : DbContext
    {
        public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options) { }

        public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<InventoryItem>(entity =>
            {
                entity.HasKey(i => i.Id);

                // Satu productId hanya boleh punya satu baris inventory.
                entity.HasIndex(i => i.ProductId).IsUnique();

                entity.Property(i => i.Stock).IsRequired();

                // Memetakan kolom sistem PostgreSQL `xmin` sebagai concurrency token.
                // EF Core otomatis menyertakannya di klausa WHERE saat UPDATE/DELETE.
                //entity.UseXminAsConcurrencyToken();
                entity.Property(i => i.Version).IsRowVersion();
            });
        }
    }
}
