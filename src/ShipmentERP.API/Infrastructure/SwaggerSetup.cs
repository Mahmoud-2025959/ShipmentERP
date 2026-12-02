using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Net.Http.Headers;
using Microsoft.OpenApi.Models;

namespace ShipmentERP.API.Infrastructure;

internal static class SwaggerSetup
{
    private const string DocumentName = "v1";
    private const string Title = "ShipmentERP API";
    private const string BearerScheme = "bearer";
    private const string BearerFormat = "JWT";
    private const string TokenHint = "Paste the accessToken from POST /api/auth/login";
    private const char NestedTypeSeparator = '+';
    private const char NamespaceSeparator = '.';

    public static IServiceCollection AddSwaggerWithJwt(this IServiceCollection services) =>
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc(DocumentName, new OpenApiInfo { Title = Title, Version = DocumentName });

            // Nested request records (e.g. ShipmentsController.AssignRequest) get unique, readable schema ids.
            options.CustomSchemaIds(type => type.FullName!.Replace(NestedTypeSeparator, NamespaceSeparator));

            var scheme = new OpenApiSecurityScheme
            {
                Name = HeaderNames.Authorization,
                Type = SecuritySchemeType.Http,
                Scheme = BearerScheme,
                BearerFormat = BearerFormat,
                In = ParameterLocation.Header,
                Description = TokenHint,
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = JwtBearerDefaults.AuthenticationScheme }
            };
            options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, scheme);
            options.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = Array.Empty<string>() });
        });
}
