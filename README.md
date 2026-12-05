# AppTemplate

## Prerequisites

Install the .NET 11 SDK and Azure Functions Core Tools v4 (a current release with .NET 11 support). The repository's `global.json` pins both the SDK baseline and the Functions MSBuild SDK, including for the generated extension project. Aspire and its local resources may require additional tooling such as Docker.

Restore and build from the repository root:

```sh
dotnet restore AppTemplate.slnx
dotnet build AppTemplate.slnx
```

To run the API directly, configure `API/local.settings.json` with `FUNCTIONS_WORKER_RUNTIME` set to `dotnet-isolated`, `AzureWebJobsStorage`, `ConnectionStrings:Storage`, and `APP_TEMPLATE_SECRETS_URI`, then run `dotnet run` from the `API` directory (Core Tools must be on `PATH`). The Aspire AppHost can supply resource configuration when running the full application. Do not commit local secrets.

.NET 11 Functions use the isolated worker model. On Azure, use Flex Consumption, Premium, Dedicated, or another supported hosting option; legacy Linux Consumption does not support .NET 10 or later. See the [Functions runtime support matrix](https://learn.microsoft.com/azure/azure-functions/functions-versions) for current plan and version support.

The AppHost uses Aspire 17.0.0; the Blazor and Foundry hosting integrations are preview packages (`17.0.0-preview.1.26567.5`). Running the complete graph requires Docker, Azure Functions Core Tools, an `environment` parameter, and Azure credentials and resource configuration for Cosmos DB, Key Vault, Service Bus, and Foundry. The Functions extensions project may emit `AZFW0108` on a solution build when it falls back to restoring during build.

## C# formatting

C# files use CRLF in the working tree (Git stores normalized LF). The solution includes the `AT0001` return and `AT0002` control-statement analyzers and their code fixes. After restoring packages, check formatting without changing files:

```sh
dotnet format whitespace AppTemplate.slnx --verify-no-changes --no-restore
dotnet format analyzers AppTemplate.slnx --diagnostics AT0001 AT0002 --severity info --verify-no-changes --no-restore
```

Run the same commands without `--verify-no-changes` to apply available fixes.
