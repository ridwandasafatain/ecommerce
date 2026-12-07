using FluentValidation;
using OrderService.Api.DTOs;

namespace OrderService.Api.Validators
{
    public class CreateOrderItemValidator : AbstractValidator<CreateOrderItemRequest>
    {
        public CreateOrderItemValidator()
        {
            RuleFor(x => x.ProductId).NotEmpty();            
            RuleFor(x => x.Quantity).GreaterThan(0);
        }
    }

    public class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
    {
        public CreateOrderRequestValidator()
        {
            RuleFor(x => x.Items).NotEmpty().WithMessage("Order harus memiliki minimal satu item.");
            RuleForEach(x => x.Items).SetValidator(new CreateOrderItemValidator());
        }
    }
}
