using System.Text.Json;
using System.Text.Json.Serialization;
using Hop.Api.Links.Models;
using Hop.Infrastructure.Persistence;
using Hop.Redirect;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace Hop.IntegrationTests;

public sealed class HopFixture : IAsyncLifetime
{
    
    private readonly MsSqlContainer _sql =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private WebApplicationFactory<CreateLinkRequest> _api = null!;
    private WebApplicationFactory<RedirectAssembly> _redirect = null!;

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task InitializeAsync()
    {
        await _sql.StartAsync();

        var connection = new SqlConnectionStringBuilder(_sql.GetConnectionString())
        {
            InitialCatalog = "hopdb"
        }.ConnectionString;

        // UseSetting, not ConfigureAppConfiguration: Aspire reads the connection string before Build().
        _api = new WebApplicationFactory<CreateLinkRequest>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:hopdb", connection)
            .UseSetting("Hop:ShortDomain", "https://hop.test")
            .ConfigureTestServices(s => s.AddExceptionHandler<ShowServerException>()));

        _redirect = new WebApplicationFactory<RedirectAssembly>().WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:hopdb", connection)
            .ConfigureTestServices(s => s.AddExceptionHandler<ShowServerException>()));

        _ = _api.Services;   // starts the Api, which creates the database and applies migrations
    }

    /// <summary>An Api client signed in as this user, or anonymous when null.</summary>
    public HttpClient Api(Guid? user = null)
    {
        var client = _api.CreateClient();
        if (user is { } id)
            client.DefaultRequestHeaders.Add("X-Dev-User", id.ToString());
        return client;
    }

    public HttpClient Redirect() =>
        _redirect.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>For setup the Api doesn't allow, such as a link that has already expired.</summary>
    public async Task WithDb(Func<HopDbContext, Task> action)
    {
        await using var scope = _api.Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<HopDbContext>());
    }

    public async Task DisposeAsync()
    {
        await _redirect.DisposeAsync();
        await _api.DisposeAsync();
        await _sql.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class HopCollection : ICollectionFixture<HopFixture>
{
    public const string Name = "hop";
}