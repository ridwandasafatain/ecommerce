namespace OrderService.Api.DTOs
{
    public record CreateOrderItemRequest(Guid ProductId, int Quantity);
    public record CreateOrderRequest(List<CreateOrderItemRequest> Items);
    public record OrderItemResponse(Guid Id, Guid ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal Subtotal);
    public record OrderResponse(
        Guid Id, Guid UserId, string Status,
        List<OrderItemResponse> Items, decimal TotalAmount,
        DateTime CreatedAt, DateTime UpdatedAt);
}
