# Tassi for .NET

Official .NET library for the [Tassi](https://tassi.pro) logistics API. Server-side only: it uses your secret key.

```bash
dotnet add package Tassi
```

.NET 8 or .NET Standard 2.0 (.NET Framework 4.6.2+). The only dependency is `System.Text.Json` on .NET Standard.

## Quick start

```csharp
using Tassi;
using Tassi.Services;

var tassi = new TassiClient(
    Environment.GetEnvironmentVariable("TASSI_SECRET_KEY")!, // tassi_sec_…
    new TassiClientOptions { Environment = TassiEnvironment.Sandbox }); // or Production

var rates = await tassi.Rates.GetAsync(new
{
    pickup_point_id = 109,
    destination = new { city = "Cotonou", country_code = "BJ", latitude = 6.3654, longitude = 2.4183 },
    package = new { weight = 1.2 },
});

var created = await tassi.Shipments.CreateAsync(
    shipment, // a dictionary or an anonymous object, with the API's snake_case fields
    options: new RequestOptions { IdempotencyKey = IdempotencyKey.ForOrder("1001", "create") });
var option = Shipments.FindOption(created, OptionType.Standard);
await tassi.Shipments.ConfirmAsync(
    (long)option!["route"]!["id"]!,
    new RequestOptions { IdempotencyKey = IdempotencyKey.ForOrder("1001", "confirm") });
```

Create one `TassiClient` and reuse it. To share connections with your app, pass an `HttpClient` from `IHttpClientFactory` in `TassiClientOptions.HttpClient`. The client only disposes the `HttpClient` it created.

Responses are `JsonObject`s, exactly as the API sends them. Charge your customer the rate's `total_price`, never the delivery option's `cost` (it excludes the Tassi commission).

Resources: `Rates`, `Shipments`, `Labels`, `Tracking`, `PickupPoints`, `WebhookEndpoints`, `Wallet`. For an endpoint not covered yet: `tassi.RequestAsync(method, path, …)`.

## Errors

Every exception extends `TassiException` (namespace `Tassi.Exceptions`):

| Exception                    | When                                                                                                                 |
| ---------------------------- | -------------------------------------------------------------------------------------------------------------------- |
| `InvalidParametersException` | Rejected before the call. `Problems` lists every problem.                                                            |
| `ApiException`               | The API answered with an error: `NotFoundException`, `UnprocessableEntityException`, `ConflictException`… See `StatusCode` and `IsTemporary`. |
| `NetworkException`           | No answer after the retries. Retry later with the same idempotency key.                                              |

Reads and writes sent with an idempotency key are retried on network errors, 429 and 5xx (2 retries, 10 s timeout by default).

## Idempotency

These methods take a `RequestOptions` with an `IdempotencyKey`: `Shipments.CreateAsync`, `ConfirmAsync` and `CancelAsync`, `PickupPoints.CreateAsync`, `WebhookEndpoints.CreateAsync` and `RollSecretAsync`, and `RequestAsync`. Without one, a random key is generated and reused across the retries. Use `IdempotencyKey.ForOrder(orderReference, step)` for a stable key per order step.

## Amounts

Amounts are decimal strings (`"11.35"`), never `double`. Use `Amount.ToCents` and `Amount.Equals` to compare or add them.

## Webhooks

```csharp
var evt = Webhook.ConstructEvent(
    rawBody,
    Request.Headers["Tassi-Signature"],
    Environment.GetEnvironmentVariable("TASSI_WEBHOOK_SECRET")!);
```

Pass the raw body, before any JSON parsing. A bad or old signature throws `SignatureVerificationException`; a missing secret throws `InvalidParametersException`. After `WebhookEndpoints.RollSecretAsync`, pass both the old and the new secret (an `IEnumerable<string>`) until your endpoint has switched over.

## Documentation

API reference and guides: [docs.tassi.pro](https://docs.tassi.pro).

## License

MIT
