using System.Net;
using Moq;
using Moq.Protected;
using Newtonsoft.Json;
using Tassi;
using Tassi.Exceptions;
using Xunit;

namespace Tassi.Tests;

[Collection("TassiTests")]
public class PackageTests
{
    public PackageTests()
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
    public async Task All_ReturnsPackagesList()
    {
        // Arrange
        var mockResponse = new
        {
            packages = new[]
            {
                new
                {
                    id = 4,
                    tracking_number = "tassi_TRK_CFE667F2DB8E9578",
                    status = "in_transit",
                    description = "Colis test",
                    weight = "5.0"
                }
            },
            meta = new { current_page = 1, total_count = 1 }
        };

        SetupMock(HttpStatusCode.OK, JsonConvert.SerializeObject(mockResponse));

        // Act
        var result = await Package.AllAsync();

        // Assert
        Assert.NotNull(result["packages"]);
    }

    [Fact]
    public async Task Retrieve_ReturnsPackage()
    {
        // Arrange
        var mockResponse = new
        {
            package = new
            {
                id = 4,
                tracking_number = "tassi_TRK_CFE667F2DB8E9578",
                status = "in_transit"
            }
        };

        SetupMock(HttpStatusCode.OK, JsonConvert.SerializeObject(mockResponse));

        // Act
        var result = await Package.RetrieveAsync(4);

        // Assert
        Assert.Equal(4L, Convert.ToInt64(result.Id));
    }

    [Fact]
    public async Task Retrieve_WithNullId_ThrowsException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<InvalidRequestException>(() => Package.RetrieveAsync(null!));
    }

    [Fact]
    public async Task Update_ReturnsUpdatedPackage()
    {
        // Arrange
        var mockResponse = new
        {
            package = new
            {
                id = 4,
                tracking_number = "tassi_TRK_CFE667F2DB8E9578",
                description = "Nouvelle description",
                weight = "15.0"
            }
        };

        SetupMock(HttpStatusCode.OK, JsonConvert.SerializeObject(mockResponse));

        // Act
        var result = await Package.UpdateAsync(4, new Dictionary<string, object>
        {
            { "description", "Nouvelle description" },
            { "weight", "15.0" }
        });

        // Assert
        Assert.Equal("Nouvelle description", result["description"]?.ToString());
    }
}