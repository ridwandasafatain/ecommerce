using Microsoft.EntityFrameworkCore;
using OrderService.Api.Clients;
using OrderService.Api.Data;
using OrderService.Api.Domain;
using OrderService.Api.DTOs;
using OrderService.Api.Exceptions;
using System.IdentityModel.Tokens.Jwt;

namespace OrderService.Api.Services
{
    public class OrderAppService
    {
        private readonly OrderDbContext _dbContext;
        private readonly ILogger<OrderAppService> _logger;
        private readonly IProductServiceClient _productServiceClient;
        private readonly IInventoryServiceClient _inventoryServiceClient;

        public OrderAppService(OrderDbContext dbContext, ILogger<OrderAppService> logger, IProductServiceClient productServiceClient, IInventoryServiceClient inventoryServiceClient)
        {
            _dbContext = dbContext;
            _logger = logger;
            _productServiceClient = productServiceClient;
            _inventoryServiceClient = inventoryServiceClient;
        }

        //public async Task<OrderResponse> CreateAsync(CreateOrderRequest request)
        //{
        //    var resolvedItems = new List<(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity)>();

        //    // 1) Ambil data produk OTORITATIF dari Product Service — bukan lagi dari client.
        //    foreach (var item in request.Items)
        //    {
        //        var product = await _productServiceClient.GetProductAsync(item.ProductId)
        //            ?? throw new NotFoundException($"Product dengan id {item.ProductId} tidak ditemukan.");

        //        resolvedItems.Add((product.Id, product.Name, product.Price, item.Quantity));
        //    }

        //    // 2) Reservasi stock per item lewat Inventory Service.
        //    //    CATATAN (lihat 2.5): kalau reservasi gagal di tengah jalan, item-item
        //    //    sebelumnya yang SUDAH direservasi TIDAK dilepas kembali di PART ini.
        //    foreach (var item in resolvedItems)
        //    {
        //        var reserved = await _inventoryServiceClient.ReserveStockAsync(item.ProductId, item.Quantity);
        //        if (!reserved)
        //        {
        //            throw new InvalidOrderException($"Stock tidak tersedia untuk product {item.ProductId}.");
        //        }
        //    }

        //    // 3) Baru setelah semua data & stock siap, bangun aggregate (PART 4).
        //    var order = Order.Create(request.UserId, resolvedItems);

        //    _dbContext.Orders.Add(order);
        //    await _dbContext.SaveChangesAsync();

        //    _logger.LogInformation("Order {OrderId} created for user {UserId}", order.Id, order.UserId);
        //    return MapToResponse(order);
        //}

        public async Task<OrderResponse> CreateAsync(Guid userId, CreateOrderRequest request)
        {
            var resolvedItems = new List<(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity)>();

            // 1) Ambil data produk. Read-only, tidak ada efek samping yang perlu dikompensasi.
            foreach (var item in request.Items)
            {
                var product = await _productServiceClient.GetProductAsync(item.ProductId)
                    ?? throw new NotFoundException($"Product dengan id {item.ProductId} tidak ditemukan.");

                resolvedItems.Add((product.Id, product.Name, product.Price, item.Quantity));
            }

            // 2) Mulai dari sini ada efek samping di service lain. Catat apa saja yang sudah direservasi.
            var reservedItems = new List<(Guid ProductId, int Quantity)>();

            try
            {
                foreach (var item in resolvedItems)
                {
                    var reservation = await _inventoryServiceClient.ReserveStockAsync(item.ProductId, item.Quantity);
                    if (!reservation.Success)
                    {
                        throw new InvalidOrderException(
                            reservation.FailureReason ?? $"Stock tidak tersedia untuk product {item.ProductId}.");
                    }
                }

                // 3) Membangun aggregate dan menyimpan juga bisa gagal SETELAH semua stock direservasi,
                //    jadi kedua langkah ini harus berada di dalam try yang sama.
                var order = Order.Create(userId, resolvedItems);

                _dbContext.Orders.Add(order);
                await _dbContext.SaveChangesAsync();

                _logger.LogInformation("Order {OrderId} created for user {UserId}", order.Id, order.UserId);
                return MapToResponse(order);
            }
            catch
            {
                await ReleaseReservedStockAsync(reservedItems);
                throw; // exception ASLI tetap dilempar ke caller, tidak tertutup oleh hasil kompensasi.
            }
        }

        public async Task<OrderResponse> GetByIdAsync(Guid id)
        {
            var order = await _dbContext.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id)
                ?? throw new NotFoundException($"Order dengan id {id} tidak ditemukan.");

            return MapToResponse(order);
        }

        public async Task<List<OrderResponse>> GetByUserIdAsync(Guid userId)
        {
            var orders = await _dbContext.Orders
                .Include(o => o.Items)
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return orders.Select(MapToResponse).ToList();
        }

        public async Task<OrderResponse> ConfirmAsync(Guid id)
        {
            var order = await _dbContext.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id)
                ?? throw new NotFoundException($"Order dengan id {id} tidak ditemukan.");

            order.Confirm(); // aturan transisi divalidasi di dalam entity, bukan di sini
            await SaveWithConflictHandlingAsync();

            return MapToResponse(order);
        }

        public async Task<OrderResponse> CancelAsync(Guid id)
        {
            var order = await _dbContext.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id)
                ?? throw new NotFoundException($"Order dengan id {id} tidak ditemukan.");

            order.Cancel();
            await SaveWithConflictHandlingAsync();

            return MapToResponse(order);
        }

        public async Task<OrderResponse> CompleteAsync(Guid id)
        {
            var order = await _dbContext.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id)
                ?? throw new NotFoundException($"Order dengan id {id} tidak ditemukan.");

            order.Complete();
            await _dbContext.SaveChangesAsync();

            return MapToResponse(order);
        }

        private static OrderResponse MapToResponse(Order order) => new(
            order.Id,
            order.UserId,
            order.Status.ToString(),
            order.Items.Select(i => new OrderItemResponse(i.Id, i.ProductId, i.ProductName, i.UnitPrice, i.Quantity, i.Subtotal)).ToList(),
            order.TotalAmount,
            order.CreatedAt,
            order.UpdatedAt);

        private async Task SaveWithConflictHandlingAsync()
        {
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new OrderConflictException("Order sedang diubah oleh proses lain. Silakan coba lagi.");
            }
        }

        private async Task ReleaseReservedStockAsync(List<(Guid ProductId, int Quantity)> reservedItems)
        {
            foreach (var (productId, quantity) in reservedItems)
            {
                try
                {
                    var released = await _inventoryServiceClient.ReleaseStockAsync(productId, quantity);
                    if (!released)
                    {
                        _logger.LogError(
                            "KOMPENSASI GAGAL: stock product {ProductId} sebanyak {Quantity} tidak berhasil dikembalikan (ditolak Inventory Service)",
                            productId, quantity);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "KOMPENSASI GAGAL: stock product {ProductId} sebanyak {Quantity} tidak berhasil dikembalikan",
                        productId, quantity);
                }
            }
        }
    }
}
