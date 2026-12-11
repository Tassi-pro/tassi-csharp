using Tassi.Exceptions;

namespace Tassi.Tests;

public class WebhookTests
{
    // Same test vector as the PHP library: signature computed independently with openssl.
    private const string Secret = "whsec_5b0d6c0f2a7e4e1c9d8b3a2f6e7c1d0a9b8c7d6e5f4a3b2c";
    private const long Now = 1762871525;
    private const string Payload =
        """{"id":4812,"type":"package.delivered","created_at":"2026-11-11T14:32:05Z","data":{"object":{"object":"package","id":22,"status":"delivered","updated_at":"2026-11-11T14:32:04.000Z"}}}""";

    // Test vector published at https://docs.tassi.pro/fr/webhooks/signatures ("Test your verification").
    private const long DocsTimestamp = 1794407525;
    private const string DocsBody =
        """{"id":4812,"type":"package.delivered","created_at":"2026-11-11T14:32:05Z","data":{"object":{"object":"package","id":22,"tracking_number":"TRK_0D71B5A9E0AAD29F","status":"delivered","previous_status":"out_for_delivery"}}}""";

    private const string DocsHeader = "t=1794407525,v1=689412a880a8aaacdc601e0ee77bdb8cbc3500c6491489d6c085dc9a86c90b2c";

    private static string Header(string secret = Secret, long t = Now) => Webhook.SignatureHeader(Payload, t, secret);

    [Fact]
    public void Accepts_the_example_from_the_tassi_documentation()
    {
        Webhook.Verify(DocsBody, DocsHeader, Secret, now: DocsTimestamp);
    }

    [Fact]
    public void Rejects_the_documentation_example_modified_by_a_single_character()
    {
        var tampered = DocsBody.Replace("\"id\":22", "\"id\":23");

        Assert.Throws<SignatureVerificationException>(() => Webhook.Verify(tampered, DocsHeader, Secret, now: DocsTimestamp));
    }

    [Fact]
    public void Computes_the_same_signature_as_openssl_and_the_php_lib()
    {
        Assert.Equal("87265452db7b1de5e4f0610ebe5566ecd017ea4e596a824f3b1c79f29f1e41ef", Webhook.Sign(Payload, Now, Secret));
    }

    [Fact]
    public void Builds_a_complete_header()
    {
        Assert.Equal(
            "t=1762871525,v1=87265452db7b1de5e4f0610ebe5566ecd017ea4e596a824f3b1c79f29f1e41ef",
            Webhook.SignatureHeader(Payload, Now, Secret));
    }

    [Fact]
    public void Accepts_a_valid_webhook()
    {
        var evt = Webhook.ConstructEvent(Payload, Header(), Secret, now: Now + 10);

        Assert.Equal(4812, (int?)evt["id"]);
        Assert.Equal("package.delivered", (string?)evt["type"]);
        Assert.Equal(22, (int?)evt["data"]?["object"]?["id"]);
    }

    [Fact]
    public void Tolerates_spaces_and_uppercase()
    {
        var signature = Webhook.Sign(Payload, Now, Secret).ToUpperInvariant();

        Webhook.Verify(Payload, $"t={Now}, v1={signature}", Secret, now: Now);
    }

    [Fact]
    public void Rejects_a_wrong_secret()
    {
        Assert.Throws<SignatureVerificationException>(() => Webhook.Verify(Payload, Header(), "whsec_other", now: Now));
    }

    [Fact]
    public void Rejects_a_re_encoded_body()
    {
        var reencoded = System.Text.Json.Nodes.JsonNode.Parse(Payload)!.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true });

        Assert.Throws<SignatureVerificationException>(() => Webhook.Verify(reencoded, Header(), Secret, now: Now));
    }

    [Fact]
    public void Rejects_a_webhook_that_is_too_old()
    {
        var error = Assert.Throws<SignatureVerificationException>(() => Webhook.Verify(Payload, Header(), Secret, now: Now + 301));

        Assert.Contains("Timestamp", error.Message);
    }

    [Fact]
    public void Honors_a_custom_tolerance()
    {
        Webhook.Verify(Payload, Header(), Secret, toleranceSeconds: 600, now: Now + 500);
        Assert.Throws<SignatureVerificationException>(() => Webhook.Verify(Payload, Header(), Secret, toleranceSeconds: 10, now: Now + 11));
    }

    [Fact]
    public void Accepts_the_old_and_the_new_secret_during_a_rotation()
    {
        Webhook.Verify(Payload, Header("whsec_new"), new[] { Secret, "whsec_new" }, now: Now);
        Webhook.Verify(Payload, Header(), new[] { Secret, "whsec_new" }, now: Now);
    }

    [Fact]
    public void Requires_a_secret()
    {
        Assert.Throws<InvalidParametersException>(() => Webhook.Verify(Payload, Header(), Array.Empty<string>(), now: Now));
        Assert.Throws<InvalidParametersException>(() => Webhook.Verify(Payload, Header(), string.Empty, now: Now));
        Assert.Throws<InvalidParametersException>(() => Webhook.ConstructEvent(Payload, Header(), string.Empty, now: Now));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("t=1762871525")]
    [InlineData("v1=abc")]
    [InlineData("t=abc,v1=abc")]
    [InlineData("t=-1,v1=abc")]
    [InlineData("t=99999999999999999999,v1=abc")]
    public void Rejects_a_malformed_header(string? bad)
    {
        Assert.Throws<SignatureVerificationException>(() => Webhook.Verify(Payload, bad, Secret, now: Now));
    }

    [Fact]
    public void Rejects_a_signed_body_that_is_not_an_event()
    {
        const string body = """{"hello":"world"}""";
        var header = Webhook.SignatureHeader(body, Now, Secret);

        var error = Assert.Throws<SignatureVerificationException>(() => Webhook.ConstructEvent(body, header, Secret, now: Now));

        Assert.Contains("not a Tassi event", error.Message);
    }

    [Fact]
    public void Rejects_a_signed_body_that_is_not_json()
    {
        const string body = "not json";
        var header = Webhook.SignatureHeader(body, Now, Secret);

        var error = Assert.Throws<SignatureVerificationException>(() => Webhook.ConstructEvent(body, header, Secret, now: Now));

        Assert.NotNull(error.InnerException);
    }
}
