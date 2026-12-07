using InventoryService.Api.Data;
using InventoryService.Api.Domain;
using InventoryService.Api.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using static InventoryService.Api.DTOs.InventoryItemDTO;

namespace InventoryService.Api.Services
{
    public class InventoryAppService
    {
        private readonly InventoryDbContext _dbContext;
        private readonly ILogger<InventoryAppService> _logger;

        public InventoryAppService(InventoryDbContext dbContext, ILogger<InventoryAppService> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task<InventoryItemResponse> CreateAsync(CreateInventoryItemRequest request)
        {
            var item = new InventoryItem
            {
                Id = Guid.NewGuid(),
                ProductId = request.ProductId,
                Stock = request.InitialStock,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _dbContext.InventoryItems.Add(item);

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Jaring pengaman sesungguhnya adalah unique index di database (Step 3),
                // bukan pengecekan di application code — dua request "create" bersamaan
                // untuk productId yang sama rentan race condition yang persis sama
                // dengan kasus reserve stock. Unique constraint di database yang benar-benar menjamin.
                throw new InvalidOperationException($"Inventory untuk product {request.ProductId} sudah ada.");
            }

            return MapToResponse(item);
        }

        public async Task<InventoryItemResponse> GetByProductIdAsync(Guid productId)
        {
            var item = await _dbContext.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId)
                ?? throw new NotFoundException($"Inventory untuk product {productId} tidak ditemukan.");

            return MapToResponse(item);
        }

        public async Task<InventoryItemResponse> ReserveStockAsync(Guid productId, int quantity)
        {
            var item = await _dbContext.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId)
                ?? throw new NotFoundException($"Inventory untuk product {productId} tidak ditemukan.");

            if (item.Stock < quantity)
            {
                throw new InsufficientStockException(
                    $"Stock tidak cukup untuk product {productId}. Tersedia: {item.Stock}, diminta: {quantity}.");
            }

            item.Stock -= quantity;
            item.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                _logger.LogWarning("Concurrency conflict saat reserve stock product {ProductId}", productId);
                throw new StockConflictException("Stock sedang diubah oleh proses lain. Silakan coba lagi.");
            }

            _logger.LogInformation(
                "Reserved {Quantity} stock untuk product {ProductId}, sisa stock {Remaining}",
                quantity, productId, item.Stock);

            return MapToResponse(item);
        }

        public async Task<InventoryItemResponse> RestockAsync(Guid productId, int quantity)
        {
            var item = await _dbContext.InventoryItems.FirstOrDefaultAsync(i => i.ProductId == productId)
                ?? throw new NotFoundException($"Inventory untuk product {productId} tidak ditemukan.");

            const int MaxStock = 100_000;
            if (item.Stock + quantity > MaxStock)
            {
                throw new StockLimitExceededException(
                    $"Restock akan membuat total stock ({item.Stock + quantity}) melebihi batas maksimum {MaxStock}.");
            }

            item.Stock += quantity;
            item.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new StockConflictException("Stock sedang diubah oleh proses lain. Silakan coba lagi.");
            }

            return MapToResponse(item);
        }

        private static InventoryItemResponse MapToResponse(InventoryItem item) =>
            new(item.Id, item.ProductId, item.Stock, item.CreatedAt, item.UpdatedAt);
    }
}
