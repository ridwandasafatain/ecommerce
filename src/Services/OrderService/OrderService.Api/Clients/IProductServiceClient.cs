using OrderService.Api.Clients.DTOs;

namespace OrderService.Api.Clients
{
    public interface IProductServiceClient
    {
        Task<ProductDTO?> GetProductAsync(Guid productId, CancellationToken cancellationToken = default);
    }
}
