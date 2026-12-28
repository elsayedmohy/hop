using System.Text.Json.Serialization;
using Hop.Api.Auth;
using Hop.Api.Links;
using Hop.Application;
using Hop.Application.Abstractions;
using Hop.Application.Common.Options;
using Hop.Infrastructure;
using Hop.Infrastructure.Persistence;
using Hop.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication(builder.Configuration);
builder.AddInfrastructure();

builder.Services.AddHttpContextAccessor();
if (builder.Environment.IsDevelopment())
    builder.Services.AddScoped<ICurrentUser, DevCurrentUser>();
else
    builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOptions<ShortLinkOptions>().ValidateOnStart();
var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex is BadHttpRequestException bad
        ? bad.StatusCode
        : StatusCodes.Status500InternalServerError
});
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    await app.ApplyMigrationsAsync();
    app.MapOpenApi();
}

app.MapDefaultEndpoints();
app.MapLinkEndpoints();

app.Run();