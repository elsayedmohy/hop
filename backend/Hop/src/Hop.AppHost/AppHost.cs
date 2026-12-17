var builder = DistributedApplication.CreateBuilder(args);

var cache = builder.AddRedis("cache")
    .WithLifetime(ContainerLifetime.Persistent);

var db = builder.AddPostgres("postgres")
    .WithLifetime(ContainerLifetime.Persistent)
    .AddDatabase("hopdb");

var rabbitmq = builder.AddRabbitMQ("rabbitmq");

builder.AddDotnetProject(
        "api",
        "../Hop.Api/Hop.Api.csproj" )
    .WithReference(db)
    .WithReference(cache)
    .WaitFor(db);

builder.AddDotnetProject(
        "redirect",
        "../Hop.Redirect/Hop.Redirect.csproj" )
    .WithReference(cache)
    .WaitFor(cache);

builder.AddDotnetProject(
        "analytics-worker",
        "../Hop.AnalyticsWorker/Hop.AnalyticsWorker.csproj")
    .WithReference(db)
    .WithReference(rabbitmq)
    .WaitFor(db)
    .WaitFor(rabbitmq);

builder.Build().Run();
