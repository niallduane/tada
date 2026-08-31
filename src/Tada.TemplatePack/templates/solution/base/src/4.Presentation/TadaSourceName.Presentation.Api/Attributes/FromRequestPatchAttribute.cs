using TadaSourceName.Domain.Core;

using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;


namespace TadaSourceName.Presentation.Api.Attributes;

[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public class FromRequestPatchAttribute : Attribute, IBindingSourceMetadata, IModelNameProvider, IModelBinderProvider
{
    public BindingSource BindingSource => BindingSource.Body;

    public string? Name { get; set; }

    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        // Check if the target type is Dictionary<string, object>
        if (context.Metadata.ModelType == typeof(PatchRequest<>))
        {
            return new BinderTypeModelBinder(typeof(RequestPatchBinder));
        }

        return null;
    }
}


public class RequestPatchBinder : IModelBinder
{
    public async Task BindModelAsync(ModelBindingContext bindingContext)
    {
        if (bindingContext == null)
        {
            throw new ArgumentNullException(nameof(bindingContext));
        }
        if (bindingContext.BindingSource != BindingSource.Body)
        {
            return;
        }

        var request = bindingContext.HttpContext.Request;

        // Ensure request body can be read
        if (!request.Body.CanRead)
        {
            bindingContext.Result = ModelBindingResult.Failed();
            return;
        }

        // Read the request body
        string requestBody;
        using (var reader = new StreamReader(request.Body))
        {
            requestBody = await reader.ReadToEndAsync();
        }
        var result = Json.Deserialize(requestBody, bindingContext.ModelMetadata.ModelType);

        Type type = bindingContext.ModelMetadata.ModelType.GetGenericArguments()[0];
        var model = Json.Deserialize(requestBody, type);

        bindingContext.Result = ModelBindingResult.Success(result);
    }
}


public class RequestPatchBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        if (context.BindingInfo.BindingSource == BindingSource.Body)
        {
            return new RequestPatchBinder();
        }
        return null;
    }
}

/// <summary>
/// Documents a <see cref="PatchRequest{T}"/> body as the model it patches, rather than as the
/// dictionary it deserialises into.
/// </summary>
public class RequestPatchOperationTransformer : IOpenApiOperationTransformer
{
    public async Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        foreach (var parameter in context.Description.ParameterDescriptions)
        {
            var patchRequestType = parameter.ModelMetadata.ModelType;

            if (!patchRequestType.IsGenericType || patchRequestType.GetGenericTypeDefinition() != typeof(PatchRequest<>))
            {
                continue;
            }

            var patchedModelType = patchRequestType.GetGenericArguments()[0];
            var patchedModelSchema = await context.GetOrCreateSchemaAsync(patchedModelType, cancellationToken: cancellationToken);

            if (operation.RequestBody?.Content is not { Count: > 0 } content)
            {
                operation.RequestBody = new OpenApiRequestBody
                {
                    Required = true,
                    Content = new Dictionary<string, OpenApiMediaType>
                    {
                        ["application/json"] = new OpenApiMediaType { Schema = patchedModelSchema }
                    }
                };

                continue;
            }

            foreach (var mediaType in content.Values)
            {
                mediaType.Schema = patchedModelSchema;
            }
        }
    }
}
