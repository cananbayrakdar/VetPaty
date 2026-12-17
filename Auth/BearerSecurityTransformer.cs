using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace VetPaty.Auth;

// OpenAPI belgesine "Bearer token" kimlik yöntemini ekler: Scalar'da token yazılacak alan çıkar.
public class BearerSecurityTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info.Title = "VetPaty API";
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            Description = "Üyenin \"Yapay Zekâ Asistanı\" sayfasında ürettiği token (vp_...)"
        };
        return Task.CompletedTask;
    }
}
