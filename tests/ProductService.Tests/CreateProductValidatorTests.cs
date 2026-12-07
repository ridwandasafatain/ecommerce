using ProductService.Api.DTOs;
using ProductService.Api.Validators;

namespace ProductService.Tests
{
    public class CreateProductValidatorTests
    {
        private readonly CreateProductValidator _validator = new();

        [Fact]
        public void Should_Fail_When_Name_Is_Empty()
        {
            var request = new ProductRequest("", "Deskripsi", 10000, "Electronics");
            var result = _validator.Validate(request);
            Assert.False(result.IsValid);
        }

        [Fact]
        public void Should_Fail_When_Price_Is_Zero_Or_Negative()
        {
            var request = new ProductRequest("Keyboard", "Deskripsi", 0, "Electronics");
            var result = _validator.Validate(request);
            Assert.False(result.IsValid);
        }

        [Fact]
        public void Should_Pass_When_Price_Is_Exactly_At_Upper_Limit()
        {
            var request = new ProductRequest("Produk Mahal", "Deskripsi", 1_000_000_000, "Electronics");
            var result = _validator.Validate(request);
            Assert.True(result.IsValid);
        }

        [Fact]
        public void Should_Fail_When_Price_Exceeds_Upper_Limit()
        {
            var request = new ProductRequest("Produk Mahal", "Deskripsi", 1_000_000_001, "Electronics");
            var result = _validator.Validate(request);
            Assert.False(result.IsValid);
        }

        [Fact]
        public void Should_Pass_For_Valid_Request()
        {
            var request = new ProductRequest("Keyboard", "Mechanical keyboard", 500000, "Electronics");
            var result = _validator.Validate(request);
            Assert.True(result.IsValid);
        }
    }
}
