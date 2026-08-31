using Asp.Versioning;
using Asp.Versioning.ApiExplorer;

using TadaSourceName.Presentation.Api.Attributes;

using Scalar.AspNetCore;

namespace TadaSourceName.Presentation.Api.Startup;

public static class OpenApiRegistration
{
    private const string ApiTitle = "TadaSourceName API";

    /// <summary>
    /// Registers an OpenAPI document per API version, served from /openapi/{version}.json
    /// </summary>
    public static IApiVersioningBuilder RegisterOpenApi(this IApiVersioningBuilder builder)
    {
        return builder.AddOpenApi(options =>
        {
            var groupName = options.Description.GroupName;

            options.Document.AddDocumentTransformer((document, context, cancellationToken) =>
            {
                document.Info.Title = $"{ApiTitle} {groupName.ToUpperInvariant()}";

                return Task.CompletedTask;
            });

            options.Document.AddOperationTransformer<RequestPatchOperationTransformer>();

            // options.Document.AddDocumentTransformer((document, context, cancellationToken) =>
            // {
            //     document.Components ??= new OpenApiComponents();
            //     document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            //     document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            //     {
            //         Description = @"JWT Authorization header using the Bearer scheme.
            //               Enter 'Bearer' [space] and then your token in the text input below.
            //               Example: 'Bearer 12345abcdef'",
            //         Name = HeaderNames.Authorization,
            //         In = ParameterLocation.Header,
            //         Type = SecuritySchemeType.Http,
            //         Scheme = "bearer",
            //         BearerFormat = "JWT"
            //     };
            //
            //     document.Security =
            //     [
            //         new OpenApiSecurityRequirement
            //         {
            //             [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            //         }
            //     ];
            //
            //     return Task.CompletedTask;
            // });
        });
    }

    /// <summary>
    /// Maps the OpenAPI documents and the Scalar API reference UI at /scalar
    /// </summary>
    public static void RegisterOpenApi(this WebApplication app)
    {
        app.MapOpenApi().WithDocumentPerVersion();

        var versions = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();

        app.MapScalarApiReference(options =>
        {
            foreach (var description in versions.ApiVersionDescriptions)
            {
                options.AddDocument(description.GroupName, $"{ApiTitle} {description.GroupName.ToUpperInvariant()}");
            }
        });
    }
}
