namespace ProductService.Api.DTOs
{
    public record ProductRequest(string Name, string Description, decimal Price, string Category);
    public record UpdateProductRequest(string Name, string Description, decimal Price, string Category);
    public record UpdateAverageRatingRequest(decimal AverageRating);    
}
