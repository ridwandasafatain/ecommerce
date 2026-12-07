using BuildingBlocks.Common;
using OrderService.Api.Exceptions;
using Polly.CircuitBreaker;
using Polly.Timeout;
using System.Net;
using System.Text.Json;

namespace OrderService.Api.Clients
{
    public class InventoryServiceClient : IInventoryServiceClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<InventoryServiceClient> _logger;

        public InventoryServiceClient(HttpClient httpClient, ILogger<InventoryServiceClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<StockReservationResult> ReserveStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default)
        {
            HttpResponseMessage response;
            try
            {
                response = await _httpClient.PutAsJsonAsync(
                    $"api/inventory/{productId}/reserve",
                    new { Quantity = quantity },
                    cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TimeoutRejectedException or BrokenCircuitException)
            {
                _logger.LogError(ex, "Inventory Service tidak bisa dihubungi untuk product {ProductId}", productId);
                throw new InventoryServiceUnavailableException("Inventory Service sedang tidak bisa diakses.");
            }

            if (response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.NotFound)
            {
                var reason = await TryReadErrorMessageAsync(response, cancellationToken);

                // Alasan penolakan sekarang tercatat di log Order sendiri,
                // jadi titik pertama untuk investigasi adalah log Order, bukan Inventory.
                _logger.LogWarning(
                    "Reservasi stock ditolak Inventory Service untuk product {ProductId} (status {StatusCode}): {Reason}",
                    productId, (int)response.StatusCode, reason);

                return new StockReservationResult(false, reason);
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Inventory Service mengembalikan status {StatusCode} untuk product {ProductId}", response.StatusCode, productId);
                throw new InventoryServiceUnavailableException("Inventory Service mengembalikan respons yang tidak diharapkan.");
            }

            return new StockReservationResult(true, null);
        }        

        public async Task<bool> ReleaseStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default)
        {
            HttpResponseMessage response;
            try
            {
                // Memakai endpoint /restock dari PART 3 sebagai aksi pengembalian stock.
                response = await _httpClient.PutAsJsonAsync(
                    $"api/inventory/{productId}/restock",
                    new { Quantity = quantity },
                    cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TimeoutRejectedException or BrokenCircuitException)
            {
                _logger.LogError(ex, "Inventory Service tidak bisa dihubungi saat melepas stock product {ProductId}", productId);
                throw new InventoryServiceUnavailableException("Inventory Service sedang tidak bisa diakses.");
            }

            // 409 (mis. konflik concurrency atau batas stock maksimum) dan 404 = gagal dilepas.
            if (response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.NotFound)
            {
                return false;
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Inventory Service mengembalikan status {StatusCode} saat melepas stock product {ProductId}", response.StatusCode, productId);
                throw new InventoryServiceUnavailableException("Inventory Service mengembalikan respons yang tidak diharapkan.");
            }

            return true;
        }

        private static async Task<string?> TryReadErrorMessageAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            try
            {
                var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(cancellationToken: cancellationToken);
                return envelope?.ErrorMessage;
            }
            catch (JsonException)
            {
                // Body bukan envelope yang diharapkan (mis. halaman error dari proxy).
                return null;
            }
        }
    }
}
