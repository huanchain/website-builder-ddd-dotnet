using System.Reflection;
using Microsoft.OpenApi.Models;

namespace WebsiteBuilder.Api.Swagger;

public static class SwaggerConfiguration
{
    public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "SiteForge Website Builder API",
                Version = "v1",
                Description = """
                    Domain-Driven Design (DDD) .NET 8 backend for a visual drag-and-drop website builder.
                    Features JWT authentication, SQL Server persistence via EF Core, Redis distributed caching
                    for published websites, starter templates, and standalone HTML5 export.

                    **Demo Account:** `demo@siteforge.dev` / `Demo@12345`
                    """,
                Contact = new OpenApiContact
                {
                    Name = "huanchain",
                    Url = new Uri("https://github.com/huanchain")
                },
                License = new OpenApiLicense
                {
                    Name = "MIT",
                    Url = new Uri("https://opensource.org/licenses/MIT")
                }
            });

            options.EnableAnnotations();

            var securityScheme = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Description = "Enter JWT Bearer token (e.g. `Bearer eyJhbGciOi...` or paste the raw token).",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            };

            options.AddSecurityDefinition("Bearer", securityScheme);
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                { securityScheme, Array.Empty<string>() }
            });

            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }
        });

        return services;
    }
}
