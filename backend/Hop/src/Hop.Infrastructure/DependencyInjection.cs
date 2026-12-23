using Hop.Application.Abstractions;
using Hop.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Hop.Infrastructure;

public static class DependencyInjection
{
    public const string DatabaseName = "hopdb";

    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        // Aspire: connection string from AppHost, plus health check, retries and tracing.
        builder.AddSqlServerDbContext<HopDbContext>(DatabaseName);

        builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<HopDbContext>());

        return builder;
    }
}