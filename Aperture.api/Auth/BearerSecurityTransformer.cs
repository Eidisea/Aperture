using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Aperture.api.Auth
{
    /// <summary>
    /// Adds the JWT sign-in to the OpenAPI document, so Swagger UI shows an Authorize button:
    /// sign in with POST /auth/login, then paste the token there (without "Bearer ").
    /// </summary>
    internal sealed class BearerSecurityTransformer : IOpenApiDocumentTransformer
    {
        public const string SchemeName = "Bearer";

        public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "The token from POST /auth/login."
            };
            document.Security ??= new List<OpenApiSecurityRequirement>();
            document.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(SchemeName, document)] = new List<string>()
            });
            return Task.CompletedTask;
        }
    }
}
