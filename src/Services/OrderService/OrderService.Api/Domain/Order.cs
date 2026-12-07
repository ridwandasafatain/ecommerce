using OrderService.Api.Exceptions;

namespace OrderService.Api.Domain
{
    public class Order
    {
        private readonly List<OrderItem> _items = new();

        public Guid Id { get; private set; }
        public Guid UserId { get; private set; }
        public OrderStatus Status { get; private set; }
        public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
        public decimal TotalAmount => _items.Sum(i => i.Subtotal);
        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }
        public uint Version { get; private set; } // untuk concurrency control, EF Core akan mengatur nilainya secara otomatis

        private Order() { } // dibutuhkan EF Core

        public static Order Create(
            Guid userId,
            IEnumerable<(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity)> items)
        {
            var itemList = items.ToList();
            if (itemList.Count == 0)
            {
                throw new InvalidOrderException("Order harus memiliki minimal satu item.");
            }

            var order = new Order
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Status = OrderStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            foreach (var item in itemList)
            {
                if (item.Quantity <= 0)
                {
                    throw new InvalidOrderException($"Quantity untuk product {item.ProductId} harus lebih dari 0.");
                }

                order._items.Add(new OrderItem(item.ProductId, item.ProductName, item.UnitPrice, item.Quantity));
            }

            return order;
        }

        public void Confirm()
        {
            if (Status != OrderStatus.Pending)
            {
                throw new InvalidOrderStateException($"Order dengan status {Status} tidak bisa dikonfirmasi.");
            }

            Status = OrderStatus.Confirmed;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Cancel()
        {
            if (Status != OrderStatus.Pending)
            {
                throw new InvalidOrderStateException($"Order dengan status {Status} tidak bisa dibatalkan.");
            }

            Status = OrderStatus.Cancelled;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Complete()
        {
            if (Status != OrderStatus.Confirmed)
            {
                throw new InvalidOrderStateException($"Order dengan status {Status} tidak bisa diselesaikan.");
            }

            Status = OrderStatus.Completed;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
