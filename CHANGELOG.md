# Changelog

## 0.1.0

First release, a full rewrite of the 2025 port.

- `TassiClient` with `TassiEnvironment.Sandbox` (default) or `Production`.
- Resources: `Rates`, `Shipments`, `Labels`, `Tracking`, `PickupPoints`, `WebhookEndpoints`, `Wallet`, all async.
- Timeouts, retries with backoff and `Retry-After`; writes are retried only with an idempotency key.
- One exception per API status, named like the PHP library.
- `Webhook.ConstructEvent()` verifies the `Tassi-Signature` header.
- Targets `net8.0` and `netstandard2.0`.
