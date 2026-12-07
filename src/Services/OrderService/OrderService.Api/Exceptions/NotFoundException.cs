namespace OrderService.Api.Exceptions
{
    public class NotFoundException : Exception
    {
        public NotFoundException(string message) : base(message) { }
    }

    public class InvalidOrderException : Exception
    {
        public InvalidOrderException(string message) : base(message) { }
    }

    public class InvalidOrderStateException : Exception
    {
        public InvalidOrderStateException(string message) : base(message) { }
    }

    public class OrderConflictException : Exception
    {
        public OrderConflictException(string message) : base(message) { }
    }

    public class ProductServiceUnavailableException : Exception
    {
        public ProductServiceUnavailableException(string message) : base(message) { }
    }

    public class InventoryServiceUnavailableException : Exception
    {
        public InventoryServiceUnavailableException(string message) : base(message) { }
    }
}
