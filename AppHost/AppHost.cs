using Aspire.Hosting.Foundry;

var builder = DistributedApplication.CreateBuilder(args);

builder.Environment.ApplicationName = "App-Template";

var enableFullIntegrations = builder.Configuration.GetValue<bool>("AppTemplate:EnableFullIntegrations");

// Azure Functions needs host storage even when the optional cloud integrations are disabled.
var storage = builder.AddAzureStorage("storage")
    .RunAsEmulator(azurite =>
    {
        azurite.WithDataVolume("data");

        azurite.WithBlobPort(10000);
        azurite.WithQueuePort(10001);
        azurite.WithTablePort(10002);

        azurite.WithEndpoint("blob", endpoint => endpoint.IsProxied = false);
        azurite.WithEndpoint("queue", endpoint => endpoint.IsProxied = false);
        azurite.WithEndpoint("table", endpoint => endpoint.IsProxied = false);
    });

var dashboardOtlpEndpoint = builder.Configuration["ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL"];
var otlpProtocol = string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_PROTOCOL"]) ? "grpc" : builder.Configuration["OTEL_EXPORTER_OTLP_PROTOCOL"];

var api = builder.AddAzureFunctionsProject("API", "../API/API.csproj")
    .WaitFor(storage)
    .WithHostStorage(storage)
    .WithEnvironment("AppTemplate__EnableFullIntegrations", enableFullIntegrations)
    .WithEnvironment("OTEL_EXPORTER_OTLP_ENDPOINT", dashboardOtlpEndpoint)
    .WithEnvironment("OTEL_EXPORTER_OTLP_PROTOCOL", otlpProtocol)
    .WithHttpHealthCheck("/api/health")
    .WithExternalHttpEndpoints();

if (enableFullIntegrations)
{
    var environment = builder.AddParameter("environment", false);
    var cache = builder.AddRedis("cache");
    var blobs = storage.AddBlobs("blobs");
    storage.AddQueues("queues");
    storage.AddTables("tables");

    var cosmosDb = builder.AddAzureCosmosDB("cosmosDb")
        .WithAccessKeyAuthentication();
    var database = cosmosDb.AddCosmosDatabase("database", "app-template");
    database.AddContainer("weather", "/id", "weather");

    var keyVault = builder.AddAzureKeyVault("app-template-secrets");
    var serviceBus = builder.AddAzureServiceBus("app-template-service-bus");
    var weatherQueue = serviceBus.AddServiceBusQueue("weather-queue", "weather-queue");

    var foundry = builder.AddFoundry("app-template-ai");
    var foundryProject = foundry.AddProject("app-template-ai-project");
    foundry.AddDeployment("gpt56-luna", FoundryModel.OpenAI.Gpt56Luna);

    api = api
        .WaitFor(blobs)
        .WithEnvironment("ConnectionStrings__Storage", blobs.Resource.ConnectionStringExpression)
        .WithEnvironment("Database__DatabaseName", database.Resource.DatabaseName)
        .WithEnvironment("Database__Key", cosmosDb.Resource.AccountKey!)
        .WithEnvironment("Global__Environment", environment)
        .WithEnvironment("APP_TEMPLATE_SECRETS_URI", keyVault.Resource.UriExpression)
        .WithReference(blobs)
        .WithReference(cache)
        .WithReference(keyVault)
        .WithReference(database)
        .WithReference(serviceBus)
        .WithReference(weatherQueue)
        .WithReference(foundryProject);

    var frontend = builder.AddBlazorWasmApp("frontend", "../Web/Web.csproj")
        .WithReference(api)
        .WithEnvironment("ApiBaseUrl", api.GetEndpoint("http"));

    builder.AddBlazorGateway("frontend-gateway")
        .WaitFor(api)
        .WithExternalHttpEndpoints()
        .WithHttpHealthCheck("/frontend/")
        .WithBlazorClientApp(frontend);
}

builder.Build().Run();
