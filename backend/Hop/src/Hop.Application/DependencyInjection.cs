using FluentValidation;
using Hop.Application.Abstractions;
using Hop.Application.Common;
using Hop.Application.Common.Behaviors;
using Hop.Application.Common.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Hop.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);

            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(PerformanceBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));

        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        services.Configure<PerformanceOptions>(configuration.GetSection(PerformanceOptions.SectionName));
        services.Configure<ShortLinkOptions>(configuration.GetSection(ShortLinkOptions.SectionName));

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<ICurrentUser, AnonymousCurrentUser>();
        return services;
    }
}