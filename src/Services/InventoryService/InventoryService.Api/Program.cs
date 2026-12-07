using FluentValidation;
using InventoryService.Api.Domain;
using InventoryService.Api.Middleware;
using InventoryService.Api.Services;
using InventoryService.Api.Validators;
using Microsoft.EntityFrameworkCore;
using static InventoryService.Api.DTOs.InventoryItemDTO;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
//builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("InventoryDb")));

builder.Services.AddScoped<InventoryAppService>();
builder.Services.AddScoped<IValidator<CreateInventoryItemRequest>, CreateInventoryItemValidator>();
builder.Services.AddScoped<IValidator<ReserveStockRequest>, ReserveStockValidator>();
builder.Services.AddScoped<IValidator<RestockRequest>, RestockValidator>();
var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    //app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
