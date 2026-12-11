using System.Text.Json.Nodes;
using Tassi.Exceptions;

namespace Tassi.Tests;

public class AmountTests
{
    [Fact]
    public void Converts_without_floating_point_errors()
    {
        Assert.Equal(1135, Amount.ToCents("11.35"));
        Assert.Equal("11.35", Amount.FromCents(1135));
        Assert.Equal("988.65", Amount.Normalize(988.65));
        Assert.Equal("1000.00", Amount.Normalize(1000));
        Assert.Equal("1000.00", Amount.Normalize(1000.0));
        Assert.Equal("11.35", Amount.Normalize(11.349));
        Assert.Equal("1.00", Amount.Normalize(JsonNode.Parse("1.0")));
        Assert.Equal("988.65", Amount.Normalize(JsonNode.Parse("988.65")));
        Assert.Equal("5.00", Amount.Normalize("5.00"));
        Assert.Null(Amount.Normalize(null));
    }

    [Fact]
    public void Normalizes_nodes_built_in_code()
    {
        Assert.Equal("12.50", Amount.Normalize(JsonValue.Create(12.5m)));
        Assert.Equal("12.50", Amount.Normalize(JsonValue.Create(12.5)));
        Assert.Equal("5.00", Amount.Normalize(JsonValue.Create("5.00")));
        Assert.Null(Amount.Normalize(JsonNode.Parse("null")));
    }

    [Fact]
    public void Rejects_nodes_that_are_not_an_amount()
    {
        Assert.Throws<ArgumentException>(() => Amount.Normalize(new JsonObject()));
        Assert.Throws<ArgumentException>(() => Amount.Normalize(new JsonArray()));
        Assert.Throws<ArgumentException>(() => Amount.Normalize(JsonValue.Create(true)));
        Assert.Throws<ArgumentException>(() => Amount.Normalize(JsonNode.Parse("true")));
    }

    [Fact]
    public void Handles_negative_amounts_and_small_values()
    {
        Assert.Equal(-1135, Amount.ToCents("-11.35"));
        Assert.Equal("-11.35", Amount.FromCents(-1135));
        Assert.Equal("0.05", Amount.FromCents(5));
        Assert.Equal(1000, Amount.ToCents("10"));
    }

    [Fact]
    public void Compares_amounts()
    {
        Assert.True(Amount.Equals("11.3", "11.30"));
        Assert.False(Amount.Equals("11.3", "11.31"));
    }

    [Fact]
    public void Rejects_more_than_two_decimals()
    {
        var error = Assert.Throws<ArgumentException>(() => Amount.ToCents("1.005"));

        Assert.Contains("2 decimals", error.Message);
    }

    [Fact]
    public void Rejects_an_invalid_amount()
    {
        Assert.Throws<ArgumentException>(() => Amount.ToCents("abc"));
        Assert.Throws<ArgumentException>(() => Amount.Normalize(true));
    }
}

public class IdempotencyKeyTests
{
    [Fact]
    public void Derives_stable_keys_for_an_order()
    {
        Assert.Equal("order-1042-confirm", IdempotencyKey.ForOrder("1042", "confirm"));
        Assert.Equal("order-1042-create-2", IdempotencyKey.ForOrder("#1042", "create", 2));
    }

    [Fact]
    public void Generates_a_random_key()
    {
        var key = IdempotencyKey.Random();

        Assert.NotEqual(key, IdempotencyKey.Random());
        Assert.InRange(key.Length, 1, IdempotencyKey.MaxLength);
    }

    [Fact]
    public void Rejects_a_key_too_long_for_the_api()
    {
        Assert.Throws<InvalidParametersException>(() => IdempotencyKey.Check(new string('x', 256)));
        Assert.Throws<InvalidParametersException>(() => IdempotencyKey.Check(string.Empty));
        Assert.Equal(255, IdempotencyKey.Check(new string('x', 255)).Length);
    }
}

public class ConstantsTests
{
    [Fact]
    public void Exposes_the_api_values()
    {
        Assert.Equal("EUR", Currency.Eur);
        Assert.Equal(new[] { "express", "standard", "economy" }, OptionType.All);
        Assert.Contains(PackageStatus.Delivered, PackageStatus.Final);
        Assert.DoesNotContain(PackageStatus.InTransit, PackageStatus.Final);
        Assert.Equal(new[] { "generated", "printed" }, LabelStatus.Printable);
        Assert.Equal(new[] { "credit", "debit" }, WalletMovementType.All);
        Assert.Equal("enabled", WebhookEndpointStatus.Enabled);
        Assert.Equal(new[] { "*" }, Tassi.Services.WebhookEndpoints.AllEvents);
    }
}
