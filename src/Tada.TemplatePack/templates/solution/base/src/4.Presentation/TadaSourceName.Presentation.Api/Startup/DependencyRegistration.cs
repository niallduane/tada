using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using TadaSourceName.Infrastructure.Database;
using TadaSourceName.Infrastructure.Database.Repositories;
using TadaSourceName.Services;

namespace TadaSourceName.Presentation.Api.Startup;

public static class DependencyRegistration
{
    public static void Register(this IServiceCollection services, IConfiguration config)
    {
        services.AddCors();

        services.AddHttpContextAccessor();

        services.AddApiVersioning(options =>
        {
            options.ReportApiVersions = true;
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
        })
        .AddMvc()
        .AddApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        })
        .RegisterOpenApi();

        services.RegisterInfrastructure(config);
        services.RegisterServices(config);
    }

    public static void RegisterInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.ConfigureDatabase(config);
        services.RegisterRepositories(config);
        // <!-- tada infrastructure injection token -->
    }
}