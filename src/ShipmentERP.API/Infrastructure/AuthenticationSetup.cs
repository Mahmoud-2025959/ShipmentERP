using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using ShipmentERP.Application.Common.Security;
using ShipmentERP.Infrastructure.Configuration;
using ShipmentERP.Infrastructure.Identity;

namespace ShipmentERP.API.Infrastructure;

internal static class AuthenticationSetup
{
    private static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
            ?? throw new InvalidOperationException(ConfigurationErrors.MissingSection(JwtOptions.SectionName));
        jwt.Validate();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = ClockSkew,
                    NameClaimType = AppClaims.Name,
                    RoleClaimType = AppClaims.Role
                };
            });

        return services;
    }

    /// <summary>
    /// One policy per permission: [Authorize(Policy = Permissions.ShipmentsWrite)].
    /// Authorization is enforced on the server for every endpoint, never only in the frontend.
    /// </summary>
    public static IServiceCollection AddPermissionAuthorization(this IServiceCollection services) =>
        services.AddAuthorization(options =>
        {
            foreach (var permission in Permissions.All)
                options.AddPolicy(permission, policy => policy.RequireAuthenticatedUser().RequireClaim(Permissions.ClaimType, permission));

            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });
}
