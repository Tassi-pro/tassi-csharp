using System.Net;
using Moq;
using Moq.Protected;
using Newtonsoft.Json;
using Tassi;
using Tassi.Exceptions;
using Xunit;

namespace Tassi.Tests;

[Collection("TassiTests")]
public class ShipmentTests
{
    public ShipmentTests()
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
    public async Task Create_ReturnsDeliveryOptions()
    {
        // Arrange
        var mockResponse = new
        {
            delivery_options = new[]
            {
                new
                {
                    id = 17,
                    option_type = "economy",
                    estimated_days = 1,
                    cost = "14.0",
                    route = new { id = 17, origin = "Cotonou", destination = "Porto-Novo" }
                },
                new
                {
                    id = 16,
                    option_type = "express",
                    estimated_days = 1,
                    cost = "20.0",
                    route = new { id = 16, origin = "Cotonou", destination = "Abomey" }
                }
            }
        };

        SetupMock(HttpStatusCode.OK, JsonConvert.SerializeObject(mockResponse));

        var payload = new Dictionary<string, object>
        {
            { "marketplace_id", "1" },
            { "customer", new Dictionary<string, object>
                {
                    { "first_name", "John" },
                    { "last_name", "Doe" },
                    { "email", "john@example.com" }
                }
            }
        };

        // Act
        var result = await Shipment.CreateAsync(payload);

        // Assert
        Assert.NotNull(result["delivery_options"]);
    }

    [Fact]
    public async Task Create_WithError_ThrowsException()
    {
        // Arrange
        SetupMock(HttpStatusCode.BadRequest, JsonConvert.SerializeObject(new { error = "Missing required fields" }));

        // Act & Assert
        await Assert.ThrowsAsync<ApiConnectionException>(() =>
            Shipment.CreateAsync(new Dictionary<string, object> { { "marketplace_id", "1" } }));
    }

    [Fact]
    public async Task Confirm_ReturnsConfirmation()
    {
        // Arrange
        var mockResponse = new
        {
            movement = new
            {
                id = 26,
                action = "debit",
                description = "Shipment cost for route ID 17",
                amount = "14.0",
                wallet_id = 7,
                created_at = "2025-12-19T15:50:50.413Z"
            },
            message = "shipment confirmed successfully"
        };

        SetupMock(HttpStatusCode.OK, JsonConvert.SerializeObject(mockResponse));

        // Act
        var result = await Shipment.ConfirmAsync(17);

        // Assert
        Assert.Equal("shipment confirmed successfully", result["message"]?.ToString());
        Assert.NotNull(result["movement"]);
    }

    [Fact]
    public async Task Confirm_WithInvalidRoute_ThrowsException()
    {
        // Arrange
        SetupMock(HttpStatusCode.NotFound, JsonConvert.SerializeObject(new { error = "Route not found" }));

        // Act & Assert
        await Assert.ThrowsAsync<ApiConnectionException>(() => Shipment.ConfirmAsync(99999));
    }
}