var builder = DistributedApplication.CreateBuilder(args);

var cache = builder.AddRedis("cache")
    .WithLifetime(ContainerLifetime.Persistent);

var db = builder.AddSqlServer("sql")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithDataVolume()
    .AddDatabase("hopdb");

var rabbitmq = builder.AddRabbitMQ("rabbitmq")
    .WithLifetime(ContainerLifetime.Persistent);

var redirect = builder.AddDotnetProject(
        "redirect",
        "../Hop.Redirect/Hop.Redirect.csproj")
    .WithReference(db)
    .WithReference(cache)
    .WithReference(rabbitmq)
    .WaitFor(db)
    .WaitFor(cache)
    .WaitFor(rabbitmq);

builder.AddDotnetProject(
        "api",
        "../Hop.Api/Hop.Api.csproj")
    .WithReference(db)
    .WithReference(cache)
    .WithEnvironment("Hop__ShortDomain", redirect.GetEndpoint("https"))
    .WaitFor(db)
    .WaitFor(cache);

builder.AddDotnetProject(
        "analytics-worker",
        "../Hop.AnalyticsWorker/Hop.AnalyticsWorker.csproj")
    .WithReference(db)
    .WithReference(rabbitmq)
    .WaitFor(db)
    .WaitFor(rabbitmq);

builder.Build().Run();