var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddConnectionString("postgres");
var redis = builder.AddConnectionString("redis");
var rabbitmq = builder.AddConnectionString("rabbitmq");

var api = builder.AddDotnetProject(
    "api",
    "../Hop.Api/Hop.Api.csproj"
);

var redirect = builder.AddDotnetProject(
    "redirect",
    "../Hop.Redirect/Hop.Redirect.csproj"
);

var analyticsWorker = builder.AddDotnetProject(
    "analytics-worker",
    "../Hop.AnalyticsWorker/Hop.AnalyticsWorker.csproj"
);

builder.Build().Run();