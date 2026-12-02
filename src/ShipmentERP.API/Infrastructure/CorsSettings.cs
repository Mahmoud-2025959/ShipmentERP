namespace ShipmentERP.API.Infrastructure;

/// <summary>The "Cors" configuration section: which browser origins may call the API.</summary>
internal sealed class CorsSettings
{
    public const string SectionName = "Cors";
    public const string FrontendPolicy = "frontend";

    /// <summary>Used when the section is missing: the Angular dev server.</summary>
    public const string DefaultOrigin = "http://localhost:4200";

    public string[] Origins { get; init; } = { DefaultOrigin };
}

internal static class CorsSetup
{
    public static IServiceCollection AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(CorsSettings.SectionName).Get<CorsSettings>() ?? new CorsSettings();

        return services.AddCors(options => options.AddPolicy(CorsSettings.FrontendPolicy, policy => policy
            .WithOrigins(settings.Origins)
            .AllowAnyHeader()
            .AllowAnyMethod()));
    }
}
