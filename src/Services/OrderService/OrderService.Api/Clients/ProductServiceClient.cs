using BuildingBlocks.Common;
using OrderService.Api.Clients.DTOs;
using OrderService.Api.Exceptions;
using Polly.CircuitBreaker;
using Polly.Timeout;
using System.Net;

namespace OrderService.Api.Clients
{
    public class ProductServiceClient : IProductServiceClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<ProductServiceClient> _logger;

        public ProductServiceClient(HttpClient httpClient, ILogger<ProductServiceClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<ProductDTO?> GetProductAsync(Guid productId, CancellationToken cancellationToken = default)
        {
            HttpResponseMessage response;
            try
            {
                response = await _httpClient.GetAsync($"api/products/{productId}", cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TimeoutRejectedException or BrokenCircuitException)
            {
                // TimeoutRejectedException & BrokenCircuitException datang dari Polly
                // (dependency Microsoft.Extensions.Http.Resilience) — bukan exception
                // bawaan HttpClient biasa, dan tidak perlu install Polly terpisah.
                _logger.LogError(ex, "Product Service tidak bisa dihubungi untuk product {ProductId}", productId);
                throw new ProductServiceUnavailableException("Product Service sedang tidak bisa diakses.");
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Product Service mengembalikan status {StatusCode} untuk product {ProductId}", response.StatusCode, productId);
                throw new ProductServiceUnavailableException("Product Service mengembalikan respons yang tidak diharapkan.");
            }

            var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<ProductDTO>>(cancellationToken: cancellationToken);
            return envelope?.Data;
        }
    }
}
