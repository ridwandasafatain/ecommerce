using Microsoft.EntityFrameworkCore;
using ProductService.Api.Data;
using ProductService.Api.Domain;
using ProductService.Api.DTOs;
using ProductService.Api.Exceptions;

namespace ProductService.Api.Services
{
    public class ProductAppService
    {
        private readonly ProductDbContext _dbContext;
        private readonly ILogger<ProductAppService> _logger;

        public ProductAppService(ProductDbContext dbContext, ILogger<ProductAppService> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task<ProductResponse> CreateAsync(ProductRequest request)
        {
            var product = new Product
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                Description = request.Description,
                Price = request.Price,
                Category = request.Category,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _dbContext.Products.Add(product);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("Product {ProductId} created", product.Id);
            return MapToResponse(product);
        }

        public async Task<ProductResponse> GetByIdAsync(Guid id)
        {
            var product = await _dbContext.Products.FindAsync(id)
                ?? throw new NotFoundException($"Product dengan id {id} tidak ditemukan.");

            return MapToResponse(product);
        }

        public async Task<List<ProductResponse>> GetAllAsync(string? category)
        {
            var query = _dbContext.Products.AsQueryable();

            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(p => p.Category == category);
            }

            var products = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return products.Select(MapToResponse).ToList();
        }

        public async Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request)
        {
            var product = await _dbContext.Products.FindAsync(id)
                ?? throw new NotFoundException($"Product dengan id {id} tidak ditemukan.");

            product.Name = request.Name;
            product.Description = request.Description;
            product.Price = request.Price;
            product.Category = request.Category;
            product.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("Product {ProductId} updated", product.Id);
            return MapToResponse(product);
        }

        public async Task<ProductResponse> UpdateAverageRatingAsync(Guid id, decimal? averageRating)
        {
            var product = await _dbContext.Products.FindAsync(id)
                ?? throw new NotFoundException($"Product dengan id {id} tidak ditemukan.");

            product.AverageRating = averageRating;
            product.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("Product {ProductId} rating updated", product.Id);
            return MapToResponse(product);
        }            

        public async Task DeleteAsync(Guid id)
        {
            var product = await _dbContext.Products.FindAsync(id)
                ?? throw new NotFoundException($"Product dengan id {id} tidak ditemukan.");

            _dbContext.Products.Remove(product);
            await _dbContext.SaveChangesAsync();

            _logger.LogInformation("Product {ProductId} deleted", product.Id);
        }

        private static ProductResponse MapToResponse(Product product) =>
            new(product.Id, product.Name, product.Description, product.Price, product.Category, product.AverageRating, product.CreatedAt, product.UpdatedAt);
    }
}
