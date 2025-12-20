using System.Net;
using Moq;
using Moq.Protected;
using Newtonsoft.Json;
using Tassi;
using Tassi.Exceptions;
using Xunit;

namespace Tassi.Tests;

[Collection("TassiTests")]
public class MarketplaceTests
{
    public MarketplaceTests()
    {
        TassiConfiguration.SetApiKey("test_api_key");
        TassiConfiguration.SetEnvironment("sandbox");
    }

    private static void SetupMock(HttpStatusCode statusCode, string content)
    {
        var mockHandler = new Mock<HttpMessageHandler>();
        mockHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = statusCode,
                Content = new StringContent(content)
            });
        var client = new HttpClient(mockHandler.Object);
        Resource.SetRequestor(new Requestor(client));
    }

    [Fact]
    public async Task Retrieve_ReturnsMarketplace()
    {
        // Arrange
        var mockResponse = new
        {
            id = 1,
            name = "Market1",
            api_name = "market1",
            website = "market1.com",
            is_active = true,
            country_code = "BJ",
            packages_count = 4
        };

        SetupMock(HttpStatusCode.OK, JsonConvert.SerializeObject(mockResponse));

        // Act
        var result = await Marketplace.RetrieveAsync(1);

        // Assert
        Assert.Equal(1L, Convert.ToInt64(result.Id));
        Assert.Equal("Market1", result["name"]?.ToString());
    }

    [Fact]
    public async Task Update_ReturnsUpdatedMarketplace()
    {
        // Arrange
        var mockResponse = new
        {
            id = 1,
            name = "Market1",
            website = "nouveau-site.com",
            is_active = true
        };

        SetupMock(HttpStatusCode.OK, JsonConvert.SerializeObject(mockResponse));

        // Act
        var result = await Marketplace.UpdateAsync(1, new Dictionary<string, object>
        {
            { "website", "nouveau-site.com" }
        });

        // Assert
        Assert.Equal("nouveau-site.com", result["website"]?.ToString());
    }

    [Fact]
    public async Task GetWalletHistory_ReturnsMovements()
    {
        // Arrange
        var mockResponse = new
        {
            wallet_movements = new[]
            {
                new { id = 7, action = "Credit", amount = "1.0", description = "Test credit" },
                new { id = 6, action = "Credit", amount = "1.0", description = "Test credit" },
                new { id = 5, action = "Debit", amount = "1.0", description = "Test debit" }
            }
        };

        SetupMock(HttpStatusCode.OK, JsonConvert.SerializeObject(mockResponse));

        // Act
        var marketplace = new Marketplace(1);
        var result = await marketplace.GetWalletHistoryAsync();

        // Assert
        Assert.NotNull(result["wallet_movements"]);
    }
}