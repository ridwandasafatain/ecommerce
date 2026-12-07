using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OrderService.Api.Clients;
using OrderService.Api.Clients.DTOs;
using OrderService.Api.Data;
using OrderService.Api.Domain;
using OrderService.Api.DTOs;
using OrderService.Api.Exceptions;
using OrderService.Api.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace OrderService.Tests
{
    public class OrderTests
    {
        private static OrderDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<OrderDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new OrderDbContext(options);
        }

        [Fact]
        public void Should_Throw_When_Creating_Order_With_No_Items()
        {
            Assert.Throws<InvalidOrderException>(() =>
                Order.Create(Guid.NewGuid(), Array.Empty<(Guid, string, decimal, int)>()));
        }

        [Fact]
        public void Should_Calculate_TotalAmount_Correctly()
        {
            var order = Order.Create(Guid.NewGuid(), new[]
            {
            (Guid.NewGuid(), "Keyboard", 500_000m, 2),
            (Guid.NewGuid(), "Mouse", 250_000m, 1)
        });

            Assert.Equal(1_250_000m, order.TotalAmount);
        }

        [Fact]
        public void Should_Not_Allow_Confirm_On_Already_Confirmed_Order()
        {
            var order = Order.Create(Guid.NewGuid(), new[] { (Guid.NewGuid(), "Keyboard", 500_000m, 1) });
            order.Confirm();

            Assert.Throws<InvalidOrderStateException>(() => order.Confirm());
        }

        [Fact]
        public void Should_Not_Allow_Cancel_On_Confirmed_Order()
        {
            var order = Order.Create(Guid.NewGuid(), new[] { (Guid.NewGuid(), "Keyboard", 500_000m, 1) });
            order.Confirm();

            Assert.Throws<InvalidOrderStateException>(() => order.Cancel());
        }

        [Fact]
        public void Should_Complete_When_Confirmed()
        {
            var order = Order.Create(Guid.NewGuid(), new[] { (Guid.NewGuid(), "Keyboard", 500_000m, 1) });
            order.Confirm();
            order.Complete();

            Assert.Equal(OrderStatus.Completed, order.Status);
        }

        [Fact]
        public void Should_Not_Complete_When_Still_Pending()
        {
            var order = Order.Create(Guid.NewGuid(), new[] { (Guid.NewGuid(), "Keyboard", 500_000m, 1) });

            Assert.Throws<InvalidOrderStateException>(() => order.Complete());
        }

        [Fact]
        public void Should_Not_Complete_Twice()
        {
            var order = Order.Create(Guid.NewGuid(), new[] { (Guid.NewGuid(), "Keyboard", 500_000m, 1) });
            order.Confirm();
            order.Complete();

            Assert.Throws<InvalidOrderStateException>(() => order.Complete());
        }

        [Fact]
        public async Task Should_Release_Already_Reserved_Stock_When_A_Later_Item_Fails()
        {
            var productA = Guid.NewGuid();
            var productB = Guid.NewGuid();

            var productClient = new Mock<IProductServiceClient>();
            productClient.Setup(c => c.GetProductAsync(productA, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ProductDTO(productA, "Keyboard", 500_000m));
            productClient.Setup(c => c.GetProductAsync(productB, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ProductDTO(productB, "Mouse", 250_000m));

            var inventoryClient = new Mock<IInventoryServiceClient>();
            // Skenario stock tersedia
            inventoryClient
                .Setup(c => c.ReserveStockAsync(productA, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StockReservationResult(true, null));

            // Skenario stock tidak cukup
            inventoryClient
                .Setup(c => c.ReserveStockAsync(productB, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StockReservationResult(false, "Stock tidak cukup. Tersedia: 1, diminta: 2."));

           
            
            inventoryClient.Setup(c => c.ReleaseStockAsync(productA, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            await using var context = CreateContext();
            var service = new OrderAppService(
                context, NullLogger<OrderAppService>.Instance, productClient.Object, inventoryClient.Object);

            var request = new CreateOrderRequest(new List<CreateOrderItemRequest>
            {
                new(productA, 1),
                new(productB, 1)
            });

            await Assert.ThrowsAsync<InvalidOrderException>(() => service.CreateAsync(Guid.NewGuid(), request));

            // Item A sudah direservasi, jadi harus dilepas. Item B gagal direservasi, jadi tidak ada yang dilepas.
            inventoryClient.Verify(c => c.ReleaseStockAsync(productA, 1, It.IsAny<CancellationToken>()), Times.Once);
            inventoryClient.Verify(c => c.ReleaseStockAsync(productB, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Should_Still_Throw_Original_Error_When_Release_Also_Fails()
        {
            var productA = Guid.NewGuid();
            var productB = Guid.NewGuid();

            var productClient = new Mock<IProductServiceClient>();
            productClient.Setup(c => c.GetProductAsync(productA, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ProductDTO(productA, "Keyboard", 500_000m));
            productClient.Setup(c => c.GetProductAsync(productB, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ProductDTO(productB, "Mouse", 250_000m));

            var inventoryClient = new Mock<IInventoryServiceClient>();
            inventoryClient.Setup(c => c.ReserveStockAsync(productA, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StockReservationResult(true, null));
            inventoryClient.Setup(c => c.ReserveStockAsync(productB, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StockReservationResult(false, "Stock tidak cukup."));
            inventoryClient.Setup(c => c.ReleaseStockAsync(productA, 1, It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InventoryServiceUnavailableException("down"));

            await using var context = CreateContext();
            var service = new OrderAppService(
                context, NullLogger<OrderAppService>.Instance, productClient.Object, inventoryClient.Object);

            var request = new CreateOrderRequest(new List<CreateOrderItemRequest>
            {
                new(productA, 1),
                new(productB, 1)
            });

            // Kegagalan kompensasi tidak boleh menutupi penyebab asli.
            await Assert.ThrowsAsync<InvalidOrderException>(() => service.CreateAsync(Guid.NewGuid(), request));
        }
    }
}
