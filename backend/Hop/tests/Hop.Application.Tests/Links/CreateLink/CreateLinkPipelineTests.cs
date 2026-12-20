using Hop.Application.Abstractions;
using Hop.Application.Common.Errors;
using Hop.Application.Features.Links.Commands.CreateLink;
using Hop.Application.Tests.Fakes;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hop.Application.Tests.Links.CreateLink;

/// <summary>Runs CreateLink through the real MediatR pipeline, behaviors included.</summary>
public class CreateLinkPipelineTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly InMemoryLinkRepository _links = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private ISender BuildSender()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Hop:ShortDomain"] = "https://hop.test" })
            .Build();

        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<TimeProvider>(new FixedTimeProvider(Now))   // before AddApplication: TryAdd keeps it
            .AddApplication(configuration)
            .AddSingleton<ILinkRepository>(_links)
            .AddSingleton<ILinkIdGenerator>(new SequentialLinkIdGenerator())
            .AddSingleton<IShortCodeGenerator, FakeShortCodeGenerator>()
            .AddSingleton<IUnitOfWork>(_unitOfWork)
            .AddSingleton<ICurrentUser>(new FakeCurrentUser());

        return services.BuildServiceProvider(validateScopes: true).CreateScope()
                       .ServiceProvider.GetRequiredService<ISender>();
    }

    [Fact]
    public async Task Invalid_command_returns_ValidationError_and_handler_never_runs()
    {
        var result = await BuildSender().Send(new CreateLinkCommand("", "a b"));

        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Contains("LongUrl", error.ToDictionary().Keys);
        Assert.Contains("CustomAlias", error.ToDictionary().Keys);
        Assert.Empty(_links.Added);
        Assert.Equal(0, _unitOfWork.SaveCalls);
    }

    [Fact]
    public async Task Valid_command_reaches_the_handler()
    {
        var result = await BuildSender().Send(new CreateLinkCommand("https://example.com"));

        Assert.True(result.IsSuccess);
        Assert.Equal("https://hop.test/gen1000", result.Value.ShortUrl);
        Assert.Single(_links.Added);
    }
}
