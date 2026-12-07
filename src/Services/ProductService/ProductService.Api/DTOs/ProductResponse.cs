namespace ProductService.Api.DTOs
{
    public record ProductResponse(Guid Id, string Name, string Description, decimal Price, string Category, decimal? AverageRating, DateTime CreatedAt, DateTime UpdatedAt);
}
