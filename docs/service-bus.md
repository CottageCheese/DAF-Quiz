# Azure Service Bus

## Overview

When a training-taker submits an attempt the API publishes a `TrainingAttemptCompletedEvent` to an Azure Service Bus topic. Two independent subscribers process the event asynchronously — the HTTP response is returned to the user before either subscriber runs.

**Event flow:**

```
POST /api/trainings/attempts/{id}/submit
    → score saved to database
    → TrainingAttemptCompletedEvent published to topic: training-events
    → HTTP 200 returned to caller

    [background — decoupled from HTTP request]
    ├── leaderboard-invalidation subscription
    │       removes leaderboard cache keys so next read is fresh
    └── training-result-notification subscription
            logs result (stub — replace with email/SignalR/push)
```

**Effect on caching** (extends `docs/redis-caching.md`):

| Cache key | TTL | Invalidated by |
|-----------|-----|----------------|
| `trainings:active` | 5 min | Admin create/update/delete/publish |
| `leaderboard:top-trainings:{count}` | 12 min | **Service Bus** — on every training submission |
| `leaderboard:top-users:{count}` | 12 min | **Service Bus** — on every training submission |

Without Service Bus the leaderboard keys expired only after 12 minutes. With it, rankings update immediately after each submission.

**When Service Bus is disabled** (empty `ConnectionStrings:ServiceBus`): a no-op `NullTrainingEventPublisher` is registered. The app runs normally; leaderboard falls back to TTL-only invalidation. No SDK is loaded, no background threads start.

---

## Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) — required for the local emulator

---

## Local Setup — Azure Service Bus Emulator

Microsoft ships an official emulator that uses the same SDK and connection string format as production Azure.

### 1. Start the emulator

The emulator requires a SQL Server companion container. Use the provided compose file from the **repo root**:

```bash
docker compose -f docker-compose.servicebus.yml up -d
```

This starts:
- `sb-sqlserver` — Azure SQL Edge on port 1433 (backing store for the emulator)
- `sb-emulator` — Service Bus emulator on port 5672, config mounted from `docs/service-bus-emulator-config.json`

Pre-created on first run:
- Topic: `training-events`
- Subscription: `leaderboard-invalidation`
- Subscription: `training-result-notification`

Stop with `docker compose -f docker-compose.servicebus.yml down`.

> Running the emulator alone (without the SQL sidecar) exits with code 139. The `SqlServer.ConnectionString` block in `service-bus-emulator-config.json` points at the `sqlserver` service hostname on the compose network.

### 2. Set the connection string

```bash
dotnet user-secrets set "ConnectionStrings:ServiceBus" \
  "Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;" \
  --project TrainingProject.Api
```

> `appsettings.json` already has `"ServiceBus": ""` as a placeholder. Never commit a real connection string there.

### 3. Run the API

```bash
cd TrainingProject.Api && dotnet run
```

Startup log will include:

```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: https://localhost:7001
```

No errors = emulator connected. If the emulator is unreachable the `ServiceBusClient` will surface errors when it first tries to send (not at startup).

---

## Verify It Is Working

Submit a training attempt (via the MVC app or Swagger at `https://localhost:7001/swagger`). Within a second the API logs should show:

```
info: TrainingProject.Api.Messaging.ServiceBusTrainingEventPublisher[0]
      Published TrainingAttemptCompletedEvent for attempt 42

info: TrainingProject.Api.Messaging.LeaderboardInvalidationConsumer[0]
      Leaderboard cache invalidated after attempt 42 (training 1)

info: TrainingProject.Api.Messaging.TrainingResultNotificationConsumer[0]
      RESULT NOTIFICATION [stub] — 'Alice' completed 'History Training': 8/10 (80.0%)
```

Then call `GET /api/leaderboard/top-users` — the response reflects the new score immediately rather than waiting up to 12 minutes for the cache TTL.

**If publish fails** (emulator stopped mid-run): the API logs an `Error` but the training result is still returned to the caller. The score is already committed to the database.

---

## Production / Azure

Use an Azure Service Bus **Standard tier** namespace (Basic tier does not support topics/subscriptions).

Create the required resources:

```bash
az servicebus namespace create --name daf-training-sb --resource-group <rg> --sku Standard
az servicebus topic create --name training-events --namespace-name daf-training-sb --resource-group <rg>
az servicebus topic subscription create --name leaderboard-invalidation --topic-name training-events --namespace-name daf-training-sb --resource-group <rg>
az servicebus topic subscription create --name training-result-notification --topic-name training-events --namespace-name daf-training-sb --resource-group <rg>
```

Set the connection string in Azure App Service configuration or Key Vault (never in `appsettings.json`):

```
ConnectionStrings__ServiceBus=Endpoint=sb://daf-training-sb.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=...
```

No code change is required — the same `ServiceBusTrainingEventPublisher` and both consumers run against real Azure.

---

## How the Code Works

| File | Role |
|------|------|
| `TrainingProject.Contracts/ITrainingEventPublisher.cs` | Interface — lives in Contracts so `TrainingService` (Domain) can depend on it without referencing Api |
| `TrainingProject.Contracts/TrainingAttemptCompletedEvent.cs` | Message contract — a flat record with all data consumers need |
| `TrainingProject.Contracts/NullTrainingEventPublisher.cs` | No-op registered when connection string is empty (CI, tests) |
| `TrainingProject.Api/Messaging/ServiceBusTrainingEventPublisher.cs` | Serialises the event to JSON and sends to the `training-events` topic. Sets `MessageId = "attempt-{id}"` for idempotency |
| `TrainingProject.Api/Messaging/LeaderboardInvalidationConsumer.cs` | `BackgroundService` — reads `leaderboard-invalidation` subscription, removes cache keys |
| `TrainingProject.Api/Messaging/TrainingResultNotificationConsumer.cs` | `BackgroundService` — reads `training-result-notification` subscription, logs result stub |

`Program.cs` registration (after the Redis block):

```csharp
var serviceBusConnection = builder.Configuration.GetConnectionString("ServiceBus");
if (!string.IsNullOrWhiteSpace(serviceBusConnection))
{
    builder.Services.AddSingleton(new ServiceBusClient(serviceBusConnection));
    builder.Services.AddSingleton<ITrainingEventPublisher, ServiceBusTrainingEventPublisher>();
    builder.Services.AddHostedService<LeaderboardInvalidationConsumer>();
    builder.Services.AddHostedService<TrainingResultNotificationConsumer>();
}
else
{
    builder.Services.AddSingleton<ITrainingEventPublisher, NullTrainingEventPublisher>();
}
```

`ServiceBusClient` is Singleton — the SDK is thread-safe and manages connection pooling internally.
