namespace InventoryService.Api.DTOs
{
    public class InventoryItemDTO
    {
        public record CreateInventoryItemRequest(Guid ProductId, int InitialStock);

        public record ReserveStockRequest(int Quantity);

        public record RestockRequest(int Quantity);

        public record InventoryItemResponse(Guid Id, Guid ProductId, int Stock, DateTime CreatedAt, DateTime UpdatedAt);
    }
}
