using System.Text.RegularExpressions;
using Tassi.Exceptions;
using static Tassi.Tests.Harness;

namespace Tassi.Tests;

public class ClientTests
{
    [Fact]
    public async Task Sends_the_key_the_user_agent_and_the_json()
    {
        var h = Make(Json(200, new { rates = Array.Empty<object>(), international = false }));
        var parameters = new
        {
            pickup_point_id = 109,
            destination = new { country_code = "BJ" },
            package = new { weight = 1.2 },
        };

        await h.Client.Rates.GetAsync(parameters);

        var call = h.Calls[0];
        Assert.Equal("https://sandbox-api.tassi.pro/rates", call.Url);
        Assert.Equal("POST", call.Method);
        Assert.Equal("Bearer tassi_sec_mkp_test", call.Header("Authorization"));
        Assert.Matches(@"^tassi-csharp/\d+\.\d+\.\d+ \.NET/\d+\.\d+$", call.Header("User-Agent"));
        Assert.StartsWith("application/json", call.Header("Content-Type"));
        Assert.Equal("application/json", call.Header("Accept"));
        Assert.True(JsonEquals(call.Json(), """{"pickup_point_id":109,"destination":{"country_code":"BJ"},"package":{"weight":1.2}}"""));
    }

    [Fact]
    public async Task Appends_the_user_agent_suffix()
    {
        var h = Make(new object[] { Json(200, new { wallet = new { } }) }, o => o.UserAgentSuffix = "my-plugin/1.2.0");

        await h.Client.Wallet.GetAsync();

        Assert.EndsWith(" my-plugin/1.2.0", h.Calls[0].Header("User-Agent"));
    }

    [Fact]
    public void Reads_the_version_from_the_package()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+$", TassiClient.Version);
        Assert.Equal("0.1.0", TassiClient.Version);
    }

    [Fact]
    public void Rejects_a_key_that_is_not_secret()
    {
        Assert.Throws<InvalidParametersException>(() => new TassiClient("tassi_pub_123"));
    }

    [Fact]
    public void Rejects_a_key_pasted_with_a_line_break_without_echoing_it()
    {
        const string pasted = "tassi_sec_mkp_abc\ntassi_sec_mkp_def";

        var error = Assert.Throws<InvalidParametersException>(() => new TassiClient(pasted));

        Assert.Contains("secret key", error.Message);
        Assert.DoesNotContain("abc", error.Message);
    }

    [Fact]
    public async Task Uses_the_sandbox_by_default()
    {
        var h = Make(Json(200, new { wallet = new { } }));
        await h.Client.Wallet.GetAsync();

        Assert.Equal("sandbox-api.tassi.pro", new Uri(h.Calls[0].Url).Host);
    }

    [Fact]
    public async Task Uses_the_production_api()
    {
        var h = Make(new object[] { Json(200, new { wallet = new { } }) }, o => o.Environment = TassiEnvironment.Production);
        await h.Client.Wallet.GetAsync();

        Assert.Equal("https://api.tassi.pro/marketplace_module/wallet", h.Calls[0].Url);
    }

    [Fact]
    public void Rejects_an_unknown_environment()
    {
        Assert.Throws<InvalidParametersException>(() => Make(Array.Empty<object>(), o => o.Environment = (TassiEnvironment)42));
    }

    [Fact]
    public void Rejects_a_negative_max_retries()
    {
        Assert.Throws<InvalidParametersException>(() => Make(Array.Empty<object>(), o => o.MaxRetries = -1));
    }

    [Fact]
    public void Rejects_a_timeout_that_is_not_positive()
    {
        Assert.Throws<InvalidParametersException>(() => Make(Array.Empty<object>(), o => o.Timeout = TimeSpan.Zero));
    }

    [Fact]
    public async Task Calls_an_operation_the_library_does_not_expose_yet()
    {
        var h = Make(Json(200, new { countries = Array.Empty<object>() }));

        await h.Client.RequestAsync("get", "countries", new Dictionary<string, object?> { ["page"] = 2, ["skipped"] = null });

        Assert.Equal("GET", h.Calls[0].Method);
        Assert.Equal("https://sandbox-api.tassi.pro/countries?page=2", h.Calls[0].Url);
    }

    [Fact]
    public async Task Wraps_a_response_that_is_not_an_object()
    {
        var h = Make(Raw(200, "[1,2]"));

        var result = await h.Client.RequestAsync("GET", "/list");

        Assert.True(JsonEquals(result, """{"value":[1,2]}"""));
    }

    [Fact]
    public async Task Returns_an_empty_object_for_an_empty_body()
    {
        var h = Make(Raw(204, string.Empty));

        Assert.Empty(await h.Client.RequestAsync("GET", "/nothing"));
    }

    [Fact]
    public async Task Rejects_an_unreadable_success_body()
    {
        var h = Make(Raw(200, "<html>"));

        await Assert.ThrowsAsync<TassiException>(() => h.Client.RequestAsync("GET", "/x"));
    }

    [Fact]
    public async Task Does_not_retry_a_post_without_idempotency_key_on_the_escape_hatch()
    {
        var h = Make(Json(503, new { }), Json(200, new { }));

        await Assert.ThrowsAsync<ServerException>(() => h.Client.RequestAsync("POST", "/things", body: new { a = 1 }));
        Assert.Single(h.Calls);
    }
}

public class ErrorMappingTests
{
    [Fact]
    public async Task Turns_an_api_error_into_an_api_exception()
    {
        var h = Make(Json(422, new { message = "No route available (no_carrier_for_segments)", errors = new { } }));

        var error = await Assert.ThrowsAsync<UnprocessableEntityException>(() => h.Client.Wallet.GetAsync());

        Assert.IsAssignableFrom<ApiException>(error);
        Assert.Equal(422, error.StatusCode);
        Assert.Equal("No route available (no_carrier_for_segments)", error.Message);
    }

    [Fact]
    public async Task Reads_a_message_given_as_a_list()
    {
        var h = Make(Json(422, new { message = new[] { "Name must be filled in", "City must be filled in" } }));

        var error = await Assert.ThrowsAsync<UnprocessableEntityException>(() => h.Client.PickupPoints.CreateAsync(new { }));

        Assert.Equal(new[] { "Name must be filled in", "City must be filled in" }, error.Messages);
        Assert.Equal("Name must be filled in; City must be filled in", error.Message);
    }

    [Fact]
    public async Task Handles_a_non_json_error_body()
    {
        var h = Make(new object[] { Raw(502, "<html>Bad gateway</html>") }, o => o.MaxRetries = 0);

        var error = await Assert.ThrowsAsync<ServerException>(() => h.Client.Wallet.GetAsync());

        Assert.Equal("HTTP error 502 returned by the Tassi API", error.Message);
    }
}

public class RetryTests
{
    [Fact]
    public async Task Retries_a_read_after_a_5xx()
    {
        var h = Make(Json(503, new { }), Json(500, new { }), Json(200, new { wallet = new { } }));

        await h.Client.Wallet.GetAsync();

        Assert.Equal(3, h.Calls.Count);
        Assert.Equal(2, h.Sleeps.Count);
    }

    [Fact]
    public async Task Backs_off_exponentially_with_jitter_capped_at_the_maximum()
    {
        var h = Make(
            new object[] { Json(500, new { }), Json(500, new { }), Json(500, new { }), Json(200, new { wallet = new { } }) },
            o => o.MaxRetries = 3);

        await h.Client.Wallet.GetAsync();

        Assert.InRange(h.Sleeps[0].TotalSeconds, 0.4, 0.6);
        Assert.InRange(h.Sleeps[1].TotalSeconds, 0.8, 1.2);
        Assert.InRange(h.Sleeps[2].TotalSeconds, 1.6, 2.4);
    }

    [Fact]
    public async Task Gives_up_after_max_retries()
    {
        var h = Make(Json(500, new { }), Json(500, new { }), Json(500, new { }));

        await Assert.ThrowsAsync<ServerException>(() => h.Client.Wallet.GetAsync());

        Assert.Equal(3, h.Calls.Count);
    }

    [Fact]
    public async Task Turns_a_network_failure_into_a_network_exception()
    {
        var h = Make(new object[] { new HttpRequestException("connection refused") }, o => o.MaxRetries = 0);

        var error = await Assert.ThrowsAsync<NetworkException>(() => h.Client.Wallet.GetAsync());

        Assert.IsType<HttpRequestException>(error.InnerException);
    }

    [Fact]
    public async Task Retries_after_a_network_failure()
    {
        var h = Make(new HttpRequestException("reset"), Json(200, new { wallet = new { } }));

        await h.Client.Wallet.GetAsync();

        Assert.Equal(2, h.Calls.Count);
    }

    [Fact]
    public async Task Turns_a_timeout_into_a_network_exception()
    {
        Func<CancellationToken, Task<HttpResponseMessage>> hang = async token =>
        {
            await Task.Delay(Timeout.Infinite, token);

            return Json(200, new { });
        };
        var h = Make(new object[] { hang }, o =>
        {
            o.Timeout = TimeSpan.FromMilliseconds(50);
            o.MaxRetries = 0;
        });

        var error = await Assert.ThrowsAsync<NetworkException>(() => h.Client.Wallet.GetAsync());

        Assert.Contains("Timed out", error.Message);
    }

    [Fact]
    public async Task Lets_the_caller_cancel()
    {
        using var source = new CancellationTokenSource();
        Func<CancellationToken, Task<HttpResponseMessage>> hang = async token =>
        {
            await source.CancelAsync();
            await Task.Delay(Timeout.Infinite, token);

            return Json(200, new { });
        };
        var h = Make(hang);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => h.Client.Wallet.GetAsync(source.Token));
        Assert.Single(h.Calls);
    }

    [Fact]
    public async Task Never_retries_a_4xx()
    {
        var h = Make(Json(422, new { message = "Insufficient funds" }));

        await Assert.ThrowsAsync<UnprocessableEntityException>(
            () => h.Client.Shipments.ConfirmAsync(614, new RequestOptions { IdempotencyKey = "order-1042-confirm" }));

        Assert.Single(h.Calls);
    }

    [Fact]
    public async Task Honors_retry_after()
    {
        var h = Make(
            Json(429, new { }, new Dictionary<string, string> { ["Retry-After"] = "3" }),
            Json(200, new { wallet = new { } }));

        await h.Client.Wallet.GetAsync();

        Assert.Equal(new[] { TimeSpan.FromSeconds(3) }, h.Sleeps);
    }

    [Fact]
    public async Task Caps_a_long_retry_after()
    {
        var h = Make(
            Json(429, new { }, new Dictionary<string, string> { ["Retry-After"] = "3600" }),
            Json(200, new { wallet = new { } }));

        await h.Client.Wallet.GetAsync();

        Assert.Equal(new[] { TimeSpan.FromSeconds(30) }, h.Sleeps);
    }

    [Fact]
    public async Task Retries_a_409_sent_with_an_idempotency_key()
    {
        var h = Make(Json(409, new { message = "In progress" }), Json(200, new { package = new { } }));

        await h.Client.Shipments.ConfirmAsync(12, new RequestOptions { IdempotencyKey = "order-1-confirm" });

        Assert.Equal(2, h.Calls.Count);
    }

    [Fact]
    public async Task Raises_an_idempotency_exception_when_a_409_persists()
    {
        var h = Make(Json(409, new { }), Json(409, new { }), Json(409, new { }));

        var error = await Assert.ThrowsAsync<IdempotencyException>(() => h.Client.Shipments.ConfirmAsync(12));

        Assert.True(error.IsTemporary);
        Assert.Equal(3, h.Calls.Count);
    }

    [Fact]
    public async Task Never_retries_a_plain_409_conflict()
    {
        var h = Make(Json(409, new { message = "Endpoint disabled", errors = new { } }));

        var error = await Assert.ThrowsAsync<ConflictException>(() => h.Client.WebhookEndpoints.TestAsync(3));

        Assert.IsNotType<IdempotencyException>(error);
        Assert.False(error.IsTemporary);
        Assert.Single(h.Calls);
    }

    [Fact]
    public async Task Retries_a_put_without_idempotency_key()
    {
        var h = Make(Json(503, new { }), Json(200, new { pickup_point = new { id = 4 } }));

        await h.Client.PickupPoints.UpdateAsync(4, new { name = "Store" });

        Assert.Equal(2, h.Calls.Count);
        Assert.Null(h.Calls[0].Header("Idempotency-Key"));
    }

    [Fact]
    public async Task Does_not_retry_the_webhook_test()
    {
        var h = Make(Json(503, new { }), Json(200, new { }));

        await Assert.ThrowsAsync<ServerException>(() => h.Client.WebhookEndpoints.TestAsync(3));

        Assert.Single(h.Calls);
    }

    [Fact]
    public async Task Treats_a_404_on_a_replayed_delete_as_already_deleted()
    {
        var h = Make(new HttpRequestException("reset"), Json(404, new { message = "Not found" }));

        await h.Client.WebhookEndpoints.DeleteAsync(3);

        Assert.Equal(2, h.Calls.Count);
    }

    [Fact]
    public async Task Still_fails_on_a_first_404()
    {
        var h = Make(Json(404, new { message = "Not found" }));

        await Assert.ThrowsAsync<NotFoundException>(() => h.Client.WebhookEndpoints.DeleteAsync(3));
    }
}
