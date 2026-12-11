# AppTemplate

## Prerequisites

Install the .NET 11 SDK and Azure Functions Core Tools v4 (a current release with .NET 11 support). The repository's `global.json` pins both the SDK baseline and the Functions MSBuild SDK, including for the generated extension project. Aspire and its local resources may require additional tooling such as Docker.

Restore and build from the repository root:

```sh
dotnet restore AppTemplate.slnx
dotnet build AppTemplate.slnx
```

## Local development

The default Aspire graph runs only the API and its health endpoint. It uses the Azurite storage emulator for the Azure Functions host and does not start Cosmos DB, Key Vault, Service Bus, Foundry, Redis, or the web frontend. No Azure subscription or Azure credentials are needed.

Prerequisites are the .NET 11 SDK pinned by `global.json`, Aspire CLI 17, Docker, and Azure Functions Core Tools v4 with .NET 11 support. From the `AppHost` directory, start the local graph:

```sh
aspire start
```

Use the Aspire dashboard to open the API's HTTP endpoint, then request `/api/health`; it returns `Healthy`. Aspire configures the Functions host storage through the local Azurite emulator. Do not commit local secrets.

## Full integration graph

The original graph, including the web frontend and optional Azure integrations, is available when configured. Set `AppTemplate__EnableFullIntegrations=true` in the AppHost environment (or set `AppTemplate:EnableFullIntegrations` in AppHost configuration), provide the Aspire `environment` parameter, and authenticate to Azure with access to the configured Cosmos DB, Key Vault, Service Bus, and Foundry resources. The graph passes the storage connection, Cosmos endpoint/key/database, environment, and Key Vault URI to the API. Redis and the remaining resource references are also enabled in this mode.

To run the API directly instead of through Aspire, configure `API/local.settings.json` with `FUNCTIONS_WORKER_RUNTIME` set to `dotnet-isolated` and `AzureWebJobsStorage`. The default local API does not register cloud clients. Set `AppTemplate:EnableFullIntegrations` to `true` only when also supplying `ConnectionStrings:Storage`, Cosmos DB settings, and `APP_TEMPLATE_SECRETS_URI`.

.NET 11 Functions use the isolated worker model. On Azure, use Flex Consumption, Premium, Dedicated, or another supported hosting option; legacy Linux Consumption does not support .NET 10 or later. See the [Functions runtime support matrix](https://learn.microsoft.com/azure/azure-functions/functions-versions) for current plan and version support.

The AppHost uses Aspire 17.0.0; the Blazor and Foundry hosting integrations are preview packages (`17.0.0-preview.1.26567.5`). Running the complete graph requires Docker, Azure Functions Core Tools, an `environment` parameter, and Azure credentials and resource configuration for Cosmos DB, Key Vault, Service Bus, and Foundry. The Functions extensions project may emit `AZFW0108` on a solution build when it falls back to restoring during build.

## C# formatting

C# files use CRLF in the working tree (Git stores normalized LF). The solution includes the `AT0001` return and `AT0002` control-statement analyzers and their code fixes. After restoring packages, check formatting without changing files:

```sh
dotnet format whitespace AppTemplate.slnx --verify-no-changes --no-restore
dotnet format analyzers AppTemplate.slnx --diagnostics AT0001 AT0002 --severity info --verify-no-changes --no-restore
```

Run the same commands without `--verify-no-changes` to apply available fixes.
