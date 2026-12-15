# Changelog

## Unreleased

### Added
- `PackageStatus`: `on_hold`, `customs_hold` and `returning`.

## 0.1.1 - 2026-12-11

- Fix: `Amount.Normalize` no longer throws `InvalidOperationException` for a `JsonValue` built in code, and rejects `JsonObject` and `JsonArray` with the documented `ArgumentException`.
- Fix: `SignatureVerificationException` keeps the parser error as its inner exception when the webhook body is not JSON.
- Breaking: a missing or empty webhook secret throws `InvalidParametersException` instead of `SignatureVerificationException`.
- Docs: .NET Framework 4.6.2+, client lifetime, idempotency methods, amounts, secret rotation.

## 0.1.0

First release.

- `TassiClient` with `TassiEnvironment.Sandbox` (default) or `Production`.
- Resources: `Rates`, `Shipments`, `Labels`, `Tracking`, `PickupPoints`, `WebhookEndpoints`, `Wallet`, all async.
- Timeouts, retries with backoff and `Retry-After`; writes are retried only with an idempotency key.
- One exception per API status.
- `Webhook.ConstructEvent()` verifies the `Tassi-Signature` header.
- Targets `net8.0` and `netstandard2.0`.
