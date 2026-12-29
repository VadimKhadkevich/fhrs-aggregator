using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace FhrsAggregator.Api.Security;

/// <summary>Marks endpoints protected by the populate secret, so Swagger UI can send the secret header.</summary>
public sealed class PopulateEndpointMetadata;

public sealed class PopulateOperationFilter : IOperationFilter
{
    public const string SchemeId = "PopulateSecret";

    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (!context.ApiDescription.ActionDescriptor.EndpointMetadata.OfType<PopulateEndpointMetadata>().Any())
        {
            return;
        }

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(SchemeId, context.Document)] = []
        });

        // Swagger UI only sends a multipart file part when the schema names the field.
        if (operation.RequestBody?.Content?.TryGetValue("multipart/form-data", out var multipart) == true)
        {
            multipart.Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "file" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["file"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
                }
            };
        }
    }
}

public static class PopulateSwaggerExtensions
{
    public static void AddPopulateEndpoint(this SwaggerGenOptions options)
    {
        options.AddSecurityDefinition(PopulateOperationFilter.SchemeId, new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = PopulateEndpointOptions.SecretHeaderName,
            Description = "Secret required by protected populate and sync endpoints."
        });
        options.OperationFilter<PopulateOperationFilter>();
    }
}
