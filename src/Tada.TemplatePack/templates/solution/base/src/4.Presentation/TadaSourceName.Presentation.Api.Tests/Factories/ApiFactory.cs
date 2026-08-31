using System.Text.Json;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Versioning;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using TadaSourceName.Domain.Core;
using TadaSourceName.Presentation.Api.Attributes;
using TadaSourceName.Presentation.Api.Controllers;
using TadaSourceName.Presentation.Api.Filters;
using TadaSourceName.Presentation.Api.Middleware;

namespace TadaSourceName.Presentation.Api.Tests.Factories;

/// <summary>
/// Hosts a slimmed-down, in-memory copy of the Sauron API for testing controllers end to end over HTTP,
/// without the real database, IDP, event bus or other infrastructure.
///
/// It wires up only the presentation concerns that shape request and response handling — controller
/// discovery, the custom model binders, the JSON contract, the exception/model-state filters, API
/// versioning routing and the real authorization pipeline — and lets each test register mock services for
/// the controllers to resolve. Authentication is stubbed (see <see cref="TestAuthHandler"/>) while
/// authorization runs for real against a caller-controlled identity (see <see cref="TestAuthContext"/>).
///
/// Usage:
/// <code>
/// api = new SlimApiFactory(services => services.AddScoped(_ => ServicesUnderTest));
/// api.AuthenticateWith(User, Permission.Feature.View);
/// var client = api.CreateClient();
/// var response = await client.GetAsync("/v1/features/{id}");
/// </code>
/// </summary>
public sealed class SlimApiFactory : IAsyncDisposable
{
    private readonly Action<IServiceCollection>? _configureServices;
    public readonly TestAuthContext AuthContext = new();
    private readonly List<HttpClient> _clients = [];
    private WebApplication? _app;

    public SlimApiFactory(Action<IServiceCollection>? configureServices = null)
    {
        _configureServices = configureServices;
    }

    /// <summary>
    /// The JSON contract the API serialises with. Deserialise response bodies with these options so tests
    /// read exactly what the API wrote.
    /// </summary>
    public JsonSerializerOptions JsonOptions { get; } = Json.SetOptions(new JsonSerializerOptions());

    /// <summary>
    /// Creates a client bound to the in-memory test server, starting the host on first use. The factory
    /// owns the client and disposes it along with the host.
    /// </summary>
    public HttpClient CreateClient()
    {
        EnsureStarted();

        var client = _app!.GetTestClient();
        _clients.Add(client);

        return client;
    }

    private void EnsureStarted()
    {
        if (_app is not null)
        {
            return;
        }

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        ConfigureServices(builder.Services);
        _configureServices?.Invoke(builder.Services);

        var app = builder.Build();
        ConfigurePipeline(app);

        app.StartAsync().GetAwaiter().GetResult();
        _app = app;
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // Mirror the API's controller configuration so binding, the JSON contract and the cross-cutting
        // filters behave exactly as in production.
        services.AddControllers(options =>
        {
            options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

            options.Filters.Add<ExceptionHandlerFilter>();
            options.Filters.Add<ModelStateFilter>();
        })
        .AddJsonOptions(options => Json.SetOptions(options.JsonSerializerOptions))
        .AddApplicationPart(typeof(HateoasController).Assembly);

        services.Configure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = true);

        services.AddApiVersioning(options =>
        {
            options.ReportApiVersions = true;
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.DefaultApiVersion = new ApiVersion(2, 0);
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
        });

        services.AddVersionedApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        });

        services.AddRouting(options => options.LowercaseUrls = true);
        services.AddHttpContextAccessor();
    }

    private static void ConfigurePipeline(WebApplication app)
    {
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
    }

    /// <summary>
    /// Shuts the host down, releasing the test server, its service provider and every client handed out.
    /// A test class holding a factory must call this, or each test case leaves a host running.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        foreach (var client in _clients)
        {
            client.Dispose();
        }

        _clients.Clear();

        if (_app is not null)
        {
            await _app.DisposeAsync();
            _app = null;
        }
    }
}