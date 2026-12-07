using FluentValidation;
using ProductService.Api.DTOs;

namespace ProductService.Api.Validators
{
    public class CreateProductValidator : AbstractValidator<ProductRequest>
    {
        public CreateProductValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Description).MaximumLength(1000);
            RuleFor(x => x.Price).GreaterThan(0).LessThanOrEqualTo(1_000_000_000);
            RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        }
    }

    public class UpdateProductValidator : AbstractValidator<UpdateProductRequest>
    {
        public UpdateProductValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Description).MaximumLength(1000);
            RuleFor(x => x.Price).GreaterThan(0).LessThanOrEqualTo(1_000_000_000);
            RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        }
    }

    public class UpdateAverageRatingValidator : AbstractValidator<UpdateAverageRatingRequest>
    {
        public UpdateAverageRatingValidator()
        {
            RuleFor(x => x.AverageRating).InclusiveBetween(0, 5);
        }
    }
}
