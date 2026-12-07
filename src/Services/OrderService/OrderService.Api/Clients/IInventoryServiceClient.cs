namespace OrderService.Api.Clients
{
    public interface IInventoryServiceClient
    {
        Task<StockReservationResult> ReserveStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
        Task<bool> ReleaseStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
    }
}
