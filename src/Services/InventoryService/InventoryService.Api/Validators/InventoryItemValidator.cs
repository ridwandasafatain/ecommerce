using FluentValidation;
using static InventoryService.Api.DTOs.InventoryItemDTO;

namespace InventoryService.Api.Validators
{
    public class CreateInventoryItemValidator : AbstractValidator<CreateInventoryItemRequest>
    {
        public CreateInventoryItemValidator()
        {
            RuleFor(x => x.ProductId).NotEmpty();
            RuleFor(x => x.InitialStock).GreaterThanOrEqualTo(0);
        }
    }

    public class ReserveStockValidator : AbstractValidator<ReserveStockRequest>
    {
        public ReserveStockValidator()
        {
            RuleFor(x => x.Quantity).GreaterThan(0);
        }
    }

    public class RestockValidator : AbstractValidator<RestockRequest>
    {
        public RestockValidator()
        {
            RuleFor(x => x.Quantity).GreaterThan(0);
        }
    }
}
