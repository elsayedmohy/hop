using Hop.Application.Abstractions;
using Hop.Infrastructure.Ids;
using Hop.Infrastructure.Persistence;
using Hop.Infrastructure.Persistence.Links;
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
        builder.Services.AddScoped<ILinkRepository, LinkRepository>();
        builder.Services.AddScoped<ILinkQueries, LinkQueries>();
        builder.Services.AddScoped<ILinkResolver, DbLinkResolver>();
        builder.Services.AddSingleton<ILinkIdGenerator, RandomLinkIdGenerator>();
        builder.Services.AddSingleton<IShortCodeGenerator, Base62ShortCodeGenerator>();
        return builder;
    }
}