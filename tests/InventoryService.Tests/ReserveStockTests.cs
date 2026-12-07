using InventoryService.Api.Data;
using InventoryService.Api.Domain;
using InventoryService.Api.Exceptions;
using InventoryService.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace InventoryService.Tests
{
    public class ReserveStockTests
    {
        private static InventoryDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<InventoryDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new InventoryDbContext(options);
        }

        [Fact]
        public async Task Should_Throw_When_Stock_Is_Insufficient()
        {
            await using var context = CreateContext();
            var productId = Guid.NewGuid();
            context.InventoryItems.Add(new InventoryItem
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                Stock = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();

            var service = new InventoryAppService(context, NullLogger<InventoryAppService>.Instance);

            await Assert.ThrowsAsync<InsufficientStockException>(() => service.ReserveStockAsync(productId, 2));
        }

        [Fact]
        public async Task Should_Reduce_Stock_When_Sufficient()
        {
            await using var context = CreateContext();
            var productId = Guid.NewGuid();
            context.InventoryItems.Add(new InventoryItem
            {
                Id = Guid.NewGuid(),
                ProductId = productId,
                Stock = 5,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();

            var service = new InventoryAppService(context, NullLogger<InventoryAppService>.Instance);
            var result = await service.ReserveStockAsync(productId, 3);

            Assert.Equal(2, result.Stock);
        }
    }
}
