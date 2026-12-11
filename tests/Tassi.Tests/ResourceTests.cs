using System.Text.Json.Nodes;
using Tassi.Exceptions;
using Tassi.Services;
using static Tassi.Tests.Harness;

namespace Tassi.Tests;

public class ShipmentTests
{
    private static Dictionary<string, object?> Shipment(Action<Dictionary<string, object?>>? change = null)
    {
        var shipment = new Dictionary<string, object?>
        {
            ["pickup_point_id"] = 109,
            ["customer"] = new Dictionary<string, object?>
            {
                ["firstname"] = "Awa",
                ["lastname"] = "Diallo",
                ["email"] = "awa@example.com",
                ["phone_prefix"] = "+229",
                ["phone_number"] = "97000000",
                ["address"] = "Carrefour Banikanni",
                ["city"] = "Parakou",
                ["country_code"] = "BJ",
            },
            ["package"] = new Dictionary<string, object?>
            {
                ["weight"] = 1.2,
                ["currency"] = "EUR",
                ["items"] = new[]
                {
                    new Dictionary<string, object?> { ["description"] = "Fabric", ["quantity"] = 2, ["unit_value"] = 15 },
                },
            },
        };
        change?.Invoke(shipment);

        return shipment;
    }

    private static async Task<IReadOnlyList<string>> Problems(Func<Task> call)
    {
        var error = await Assert.ThrowsAsync<InvalidParametersException>(call);

        return error.Problems;
    }

    [Fact]
    public async Task Keeps_the_same_idempotency_key_on_every_attempt()
    {
        var h = Make(
            new HttpRequestException("reset"),
            Json(503, new { }),
            Json(201, new { shipment = new { id = 1 }, delivery_options = Array.Empty<object>() }));

        await h.Client.Shipments.CreateAsync(Shipment());

        var keys = h.Calls.Select(c => c.Header("Idempotency-Key")).ToList();
        Assert.Equal(3, keys.Count);
        Assert.False(string.IsNullOrEmpty(keys[0]));
        Assert.Single(keys.Distinct());
    }

    [Fact]
    public async Task Sends_the_given_idempotency_key()
    {
        var h = Make(Json(201, new { shipment = new { id = 1 }, delivery_options = Array.Empty<object>() }));

        await h.Client.Shipments.CreateAsync(Shipment(), options: new RequestOptions { IdempotencyKey = "order-1001-create" });

        Assert.Equal("order-1001-create", h.Calls[0].Header("Idempotency-Key"));
    }

    [Fact]
    public async Task Rejects_an_invalid_idempotency_key_without_a_network_call()
    {
        var h = Make();

        await Assert.ThrowsAsync<InvalidParametersException>(
            () => h.Client.Shipments.ConfirmAsync(1, new RequestOptions { IdempotencyKey = new string('x', 300) }));
        Assert.Empty(h.Calls);
    }

    [Fact]
    public async Task Requires_at_least_one_item_without_a_network_call()
    {
        var h = Make();
        var parameters = Shipment(s => ((Dictionary<string, object?>)s["package"]!)["items"] = Array.Empty<object>());

        var list = await Problems(() => h.Client.Shipments.CreateAsync(parameters));

        Assert.Contains("The package must contain at least one item.", list);
        Assert.Empty(h.Calls);
    }

    [Fact]
    public async Task Requires_the_address_even_with_coordinates()
    {
        var h = Make();
        var parameters = Shipment(s => s["customer"] = new Dictionary<string, object?>
        {
            ["firstname"] = "Awa",
            ["lastname"] = "Diallo",
            ["email"] = "awa@example.com",
            ["phone_number"] = "97000000",
            ["address"] = string.Empty,
            ["latitude"] = 9.35,
            ["longitude"] = 2.63,
        });

        var list = await Problems(() => h.Client.Shipments.CreateAsync(parameters));

        Assert.Equal(new[] { "Customer: address is required, even with GPS coordinates." }, list);
    }

    [Fact]
    public async Task Accepts_an_existing_customer_id()
    {
        var h = Make(Json(201, new { shipment = new { id = 1 }, delivery_options = Array.Empty<object>() }));
        var parameters = Shipment(s =>
        {
            s.Remove("customer");
            s["customer_id"] = 7;
        });

        await h.Client.Shipments.CreateAsync(parameters);

        Assert.Single(h.Calls);
    }

    [Fact]
    public async Task Lists_every_problem_at_once()
    {
        var h = Make();

        var list = await Problems(() => h.Client.Shipments.CreateAsync(new { }));

        Assert.Equal(
            new[] { "The pickup point is required.", "The customer is required.", "The package is required." },
            list);
    }

    [Fact]
    public async Task Requires_an_hs_code_for_international_shipments()
    {
        var h = Make();

        var list = await Problems(() => h.Client.Shipments.CreateAsync(Shipment(), international: true));

        Assert.Equal(new[] { "Item 1: HS code is required for an international shipment." }, list);
    }

    [Fact]
    public async Task Validates_every_item()
    {
        var h = Make();
        var parameters = Shipment(s => ((Dictionary<string, object?>)s["package"]!)["items"] = new object[]
        {
            new { description = " ", quantity = 0, unit_value = -1 },
            "nope",
        });

        var list = await Problems(() => h.Client.Shipments.CreateAsync(parameters));

        Assert.Equal(
            new[]
            {
                "Item 1: description is required.",
                "Item 1: quantity must be an integer of at least 1.",
                "Item 1: unit value is required.",
                "Item 2: invalid format.",
            },
            list);
    }

    [Fact]
    public async Task Rejects_a_currency_other_than_the_euro()
    {
        var h = Make();
        var parameters = Shipment(s => ((Dictionary<string, object?>)s["package"]!)["currency"] = "XOF");

        var list = await Problems(() => h.Client.Shipments.CreateAsync(parameters));

        Assert.Equal(new[] { "Only the euro (EUR) is accepted." }, list);
    }

    [Fact]
    public async Task Rejects_a_weight_that_is_not_positive()
    {
        var h = Make();
        var parameters = Shipment(s => ((Dictionary<string, object?>)s["package"]!)["weight"] = 0);

        var list = await Problems(() => h.Client.Shipments.CreateAsync(parameters));

        Assert.Equal(new[] { "The package weight must be greater than 0 kg." }, list);
    }

    [Fact]
    public async Task Accepts_numeric_strings_for_the_weight_and_the_unit_value()
    {
        var h = Make(Json(201, new { shipment = new { id = 1 }, delivery_options = Array.Empty<object>() }));
        var parameters = Shipment(s =>
        {
            var package = (Dictionary<string, object?>)s["package"]!;
            package["weight"] = "1.2";
            package["items"] = new[]
            {
                new Dictionary<string, object?> { ["description"] = "Fabric", ["quantity"] = 2, ["unit_value"] = "15.50" },
            };
        });

        await h.Client.Shipments.CreateAsync(parameters);

        Assert.Single(h.Calls);
    }

    [Fact]
    public async Task Confirms_the_chosen_route()
    {
        var h = Make(Json(200, new { package = new { } }));

        await h.Client.Shipments.ConfirmAsync(611, new RequestOptions { IdempotencyKey = "order-1001-confirm" });

        Assert.Equal("https://sandbox-api.tassi.pro/shipments/confirm", h.Calls[0].Url);
        Assert.True(JsonEquals(h.Calls[0].Json(), """{"route_id":611}"""));
    }

    [Fact]
    public async Task Cancels_without_a_body_when_no_reason_is_given()
    {
        var h = Make(Json(200, new { message = "ok" }));

        await h.Client.Shipments.CancelAsync(329);

        Assert.Equal("https://sandbox-api.tassi.pro/shipments/329/cancel", h.Calls[0].Url);
        Assert.Null(h.Calls[0].Body);
        Assert.False(string.IsNullOrEmpty(h.Calls[0].Header("Idempotency-Key")));
    }

    [Fact]
    public async Task Cancels_with_a_reason()
    {
        var h = Make(Json(200, new { message = "ok" }));

        await h.Client.Shipments.CancelAsync(329, "Order cancelled");

        Assert.True(JsonEquals(h.Calls[0].Json(), """{"reason":"Order cancelled"}"""));
    }

    [Fact]
    public async Task Gets_a_package()
    {
        var h = Make(Json(200, new { package = new { id = 22 } }));

        var result = await h.Client.Shipments.GetAsync(22);

        Assert.Equal("https://sandbox-api.tassi.pro/packages/22", h.Calls[0].Url);
        Assert.Equal(22, (int)result["package"]!["id"]!);
    }

    [Fact]
    public async Task Searches_with_snake_case_query_parameters()
    {
        var h = Make(Json(200, new { data = Array.Empty<object>(), pagination = new { } }));

        await h.Client.Shipments.SearchAsync("TRK", 2, 50);

        Assert.Equal("https://sandbox-api.tassi.pro/shipments/search?q=TRK&page=2&per_page=50", h.Calls[0].Url);
    }

    [Fact]
    public async Task Rejects_an_invalid_id_without_a_network_call()
    {
        var h = Make();

        await Assert.ThrowsAsync<InvalidParametersException>(() => h.Client.Shipments.GetAsync(0));
        Assert.Empty(h.Calls);
    }

    [Fact]
    public void The_price_to_charge_is_total_price_not_cost()
    {
        var rates = JsonNode.Parse("""{"rates":[{"option_type":"economy","total_price":"11.35","carrier_cost":"11.13"}],"international":false}""")!.AsObject();
        var created = JsonNode.Parse("""{"shipment":{"id":1},"delivery_options":[{"option_type":"economy","cost":"11.13","route":{"id":611}}]}""")!.AsObject();

        Assert.Equal("11.35", (string?)Rates.Find(rates, OptionType.Economy)?["total_price"]);
        Assert.Equal(611, (int?)Shipments.FindOption(created, OptionType.Economy)?["route"]?["id"]);
        Assert.Null(Shipments.FindOption(created, OptionType.Express));
        Assert.Null(Rates.Find(new JsonObject(), OptionType.Express));
    }
}

public class RateTests
{
    [Fact]
    public async Task Lists_every_problem_at_once()
    {
        var h = Make();

        var error = await Assert.ThrowsAsync<InvalidParametersException>(() => h.Client.Rates.GetAsync(new { package = new { weight = 0 } }));

        Assert.Equal(
            new[]
            {
                "The pickup point is required.",
                "The destination country is required.",
                "The package weight must be greater than 0 kg.",
            },
            error.Problems);
        Assert.Empty(h.Calls);
    }

    [Fact]
    public async Task Retries_without_an_idempotency_key()
    {
        var h = Make(Json(503, new { }), Json(200, new { rates = Array.Empty<object>() }));

        await h.Client.Rates.GetAsync(new { pickup_point_id = 1, destination = new { country_code = "BJ" }, package = new { weight = "1.5" } });

        Assert.Equal(2, h.Calls.Count);
        Assert.Null(h.Calls[0].Header("Idempotency-Key"));
    }
}

public class LabelTests
{
    [Fact]
    public async Task Returns_the_latest_printable_label()
    {
        var h = Make(Json(200, new
        {
            shipping_labels = new object[]
            {
                new { id = 3, status = "failed" },
                new { id = 2, status = "generated", download_url = "https://x/2.pdf" },
            },
        }));

        var label = await h.Client.Labels.LatestAsync(22);

        Assert.Equal(2, (int?)label?["id"]);
        Assert.Equal("https://sandbox-api.tassi.pro/packages/22/shipping_labels", h.Calls[0].Url);
    }

    [Fact]
    public async Task Returns_null_when_no_label_is_printable()
    {
        var h = Make(Json(200, new { shipping_labels = new object[] { new { id = 3, status = "expired" } } }));

        Assert.Null(await h.Client.Labels.LatestAsync(22));
    }

    [Fact]
    public async Task Gets_one_label()
    {
        var h = Make(Json(200, new { shipping_label = new { id = 2 } }));

        await h.Client.Labels.GetAsync(22, 2);

        Assert.Equal("https://sandbox-api.tassi.pro/packages/22/shipping_labels/2", h.Calls[0].Url);
    }
}

public class TrackingTests
{
    [Fact]
    public async Task Is_public_so_no_key_is_sent()
    {
        var h = Make(Json(200, new { shipment = new { } }));

        await h.Client.Tracking.GetAsync("TRK_D28A6BEF46281A67");

        Assert.Null(h.Calls[0].Header("Authorization"));
        Assert.Equal("https://sandbox-api.tassi.pro/tracking/TRK_D28A6BEF46281A67", h.Calls[0].Url);
    }

    [Fact]
    public async Task Encodes_the_tracking_number()
    {
        var h = Make(Json(200, new { }));

        await h.Client.Tracking.GetAsync(" TRK 1/2 ");

        Assert.Equal("https://sandbox-api.tassi.pro/tracking/TRK%201%2F2", h.Calls[0].Url);
    }

    [Fact]
    public async Task Rejects_an_empty_tracking_number()
    {
        var h = Make();

        await Assert.ThrowsAsync<InvalidParametersException>(() => h.Client.Tracking.GetAsync("  "));
    }
}

public class PickupPointTests
{
    [Fact]
    public async Task Lists_only_the_serviceable_points()
    {
        var h = Make(Json(200, new { pickup_points = Array.Empty<object>() }));

        await h.Client.PickupPoints.ListAsync(serviceableOnly: true);

        Assert.Equal("https://sandbox-api.tassi.pro/marketplace_module/pickup_points?serviceable=1", h.Calls[0].Url);
    }

    [Fact]
    public async Task Lists_a_page()
    {
        var h = Make(Json(200, new { pickup_points = Array.Empty<object>() }));

        await h.Client.PickupPoints.ListAsync(page: 3);

        Assert.Equal("https://sandbox-api.tassi.pro/marketplace_module/pickup_points?page=3", h.Calls[0].Url);
    }

    [Fact]
    public async Task Wraps_the_fields_in_pickup_point_and_sends_a_key()
    {
        var h = Make(Json(201, new { pickup_point = new { id = 1 } }));

        await h.Client.PickupPoints.CreateAsync(new { name = "Store", city = "Cotonou" });

        Assert.True(JsonEquals(h.Calls[0].Json(), """{"pickup_point":{"name":"Store","city":"Cotonou"}}"""));
        Assert.False(string.IsNullOrEmpty(h.Calls[0].Header("Idempotency-Key")));
    }

    [Fact]
    public async Task Updates_with_a_put_and_deletes()
    {
        var h = Make(Json(200, new { pickup_point = new { id = 4 } }), Json(200, new { }));

        await h.Client.PickupPoints.UpdateAsync(4, new { name = "New" });
        await h.Client.PickupPoints.DeleteAsync(4);
        await Task.CompletedTask;

        Assert.Equal("PUT", h.Calls[0].Method);
        Assert.Equal("https://sandbox-api.tassi.pro/marketplace_module/pickup_points/4", h.Calls[0].Url);
        Assert.Equal("DELETE", h.Calls[1].Method);
    }

    [Fact]
    public async Task Gets_one_point()
    {
        var h = Make(Json(200, new { pickup_point = new { id = 4 } }));

        await h.Client.PickupPoints.GetAsync(4);

        Assert.Equal("https://sandbox-api.tassi.pro/marketplace_module/pickup_points/4", h.Calls[0].Url);
    }
}

public class WebhookEndpointTests
{
    [Fact]
    public async Task Subscribes_to_every_event_by_default()
    {
        var h = Make(Json(201, new { webhook_endpoint = new { id = 1, secret = "whsec_x" } }));

        await h.Client.WebhookEndpoints.CreateAsync("https://shop.example/webhooks/tassi");

        Assert.True(JsonEquals(h.Calls[0].Json(), """{"url":"https://shop.example/webhooks/tassi","enabled_events":["*"]}"""));
        Assert.False(string.IsNullOrEmpty(h.Calls[0].Header("Idempotency-Key")));
    }

    [Fact]
    public async Task Sends_the_events_and_the_description()
    {
        var h = Make(Json(201, new { webhook_endpoint = new { id = 1 } }));

        await h.Client.WebhookEndpoints.CreateAsync(
            "https://shop.example/hook",
            new[] { "package.delivered" },
            "Shop",
            new RequestOptions { IdempotencyKey = "k-1" });

        Assert.True(JsonEquals(
            h.Calls[0].Json(),
            """{"url":"https://shop.example/hook","enabled_events":["package.delivered"],"description":"Shop"}"""));
        Assert.Equal("k-1", h.Calls[0].Header("Idempotency-Key"));
    }

    [Fact]
    public async Task Requires_an_https_url()
    {
        var h = Make();

        await Assert.ThrowsAsync<InvalidParametersException>(() => h.Client.WebhookEndpoints.CreateAsync("http://shop.example/hook"));
        Assert.Empty(h.Calls);
    }

    [Fact]
    public async Task Re_enables_an_endpoint()
    {
        var h = Make(Json(200, new { webhook_endpoint = new { id = 4 } }));

        await h.Client.WebhookEndpoints.EnableAsync(4);

        Assert.Equal("PATCH", h.Calls[0].Method);
        Assert.True(JsonEquals(h.Calls[0].Json(), """{"status":"enabled"}"""));
    }

    [Fact]
    public async Task Rolls_the_secret_with_a_key_and_tests_the_endpoint()
    {
        var h = Make(Json(200, new { webhook_endpoint = new { id = 4, secret = "whsec_new" } }), Json(200, new { webhook_delivery = new { } }));

        await h.Client.WebhookEndpoints.RollSecretAsync(4);
        await h.Client.WebhookEndpoints.TestAsync(4);

        Assert.Equal("https://sandbox-api.tassi.pro/webhook_endpoints/4/roll_secret", h.Calls[0].Url);
        Assert.False(string.IsNullOrEmpty(h.Calls[0].Header("Idempotency-Key")));
        Assert.Equal("https://sandbox-api.tassi.pro/webhook_endpoints/4/test", h.Calls[1].Url);
        Assert.Null(h.Calls[1].Header("Idempotency-Key"));
    }

    [Fact]
    public async Task Lists_gets_and_updates()
    {
        var h = Make(Json(200, new { webhook_endpoints = Array.Empty<object>() }), Json(200, new { }), Json(200, new { }));

        await h.Client.WebhookEndpoints.ListAsync();
        await h.Client.WebhookEndpoints.GetAsync(4);
        await h.Client.WebhookEndpoints.UpdateAsync(4, new { description = "New" });

        Assert.Equal(new[] { "GET", "GET", "PATCH" }, h.Calls.Select(c => c.Method));
        Assert.True(JsonEquals(h.Calls[2].Json(), """{"description":"New"}"""));
    }
}

public class WalletTests
{
    [Fact]
    public async Task Converts_wallet_amounts_to_strings()
    {
        // Raw body, exactly as the sandbox returned it.
        var h = Make(Raw(200, """{"wallet":{"balance":1000.0,"held_amount":11.35,"available_balance":988.65,"currency":"EUR"}}"""));

        var data = await h.Client.Wallet.GetAsync();

        var wallet = data["wallet"]!;
        Assert.Equal("1000.00", (string?)wallet["balance"]);
        Assert.Equal("11.35", (string?)wallet["held_amount"]);
        Assert.Equal("988.65", (string?)wallet["available_balance"]);
        Assert.Equal("EUR", (string?)wallet["currency"]);
        Assert.Equal("https://sandbox-api.tassi.pro/marketplace_module/wallet", h.Calls[0].Url);
    }

    [Fact]
    public async Task Filters_the_history_by_movement_type()
    {
        var h = Make(Json(200, new { wallet_movements = Array.Empty<object>(), meta = new { } }));

        await h.Client.Wallet.HistoryAsync(WalletMovementType.Debit, perPage: 20);

        Assert.Equal("https://sandbox-api.tassi.pro/marketplace_module/wallet/history?type=debit&per_page=20", h.Calls[0].Url);
    }

    [Fact]
    public async Task Rejects_an_unknown_movement_type()
    {
        var h = Make();

        await Assert.ThrowsAsync<InvalidParametersException>(() => h.Client.Wallet.HistoryAsync("refund"));
        Assert.Empty(h.Calls);
    }
}
