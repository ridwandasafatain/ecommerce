namespace InventoryService.Api.Exceptions
{
    public class NotFoundException : Exception
    {
        public NotFoundException(string message) : base(message) { }
    }

    public class InsufficientStockException : Exception
    {
        public InsufficientStockException(string message) : base(message) { }
    }

    public class StockConflictException : Exception
    {
        public StockConflictException(string message) : base(message) { }
    }

    public class StockLimitExceededException : Exception
    {
        public StockLimitExceededException(string message) : base(message) { }
    }
}
