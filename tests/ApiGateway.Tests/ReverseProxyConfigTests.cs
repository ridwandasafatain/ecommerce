
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;

namespace ApiGateway.Tests
{
    public class ReverseProxyConfigTests
    {
        private static IConfiguration LoadConfig() =>
            new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json")
                .Build();

        [Fact]
        public void Every_Route_Should_Reference_An_Existing_Cluster()
        {
            var config = LoadConfig();
            var routes = config.GetSection("ReverseProxy:Routes").GetChildren().ToList();
            var clusterIds = config.GetSection("ReverseProxy:Clusters").GetChildren().Select(c => c.Key).ToHashSet();

            Assert.NotEmpty(routes);

            foreach (var route in routes)
            {
                var clusterId = route["ClusterId"];
                Assert.True(clusterIds.Contains(clusterId!), $"Route '{route.Key}' menunjuk ke ClusterId '{clusterId}' yang tidak ada di Clusters.");
            }
        }

        [Fact]
        public void Every_Route_Should_Have_A_RateLimiterPolicy()
        {
            var config = LoadConfig();
            var routes = config.GetSection("ReverseProxy:Routes").GetChildren().ToList();

            foreach (var route in routes)
            {
                Assert.False(string.IsNullOrEmpty(route["RateLimiterPolicy"]), $"Route '{route.Key}' tidak punya RateLimiterPolicy.");
            }
        }
    }
}
