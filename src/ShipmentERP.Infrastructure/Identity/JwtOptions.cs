using ShipmentERP.Infrastructure.Configuration;

namespace ShipmentERP.Infrastructure.Identity;

/// <summary>The "Jwt" configuration section. All values come from configuration (appsettings, user-secrets, environment).</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Minimum key length for HMAC-SHA256 (256 bits).</summary>
    public const int MinSigningKeyLength = 32;

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;

    /// <summary>HMAC-SHA256 key. Comes from user-secrets / environment in real deployments.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; }

    /// <summary>Fails start-up with a clear message instead of issuing tokens nobody can validate.</summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer))
            throw new InvalidOperationException(ConfigurationErrors.MissingValue(SectionName, nameof(Issuer)));
        if (string.IsNullOrWhiteSpace(Audience))
            throw new InvalidOperationException(ConfigurationErrors.MissingValue(SectionName, nameof(Audience)));
        if (string.IsNullOrWhiteSpace(SigningKey) || SigningKey.Length < MinSigningKeyLength)
            throw new InvalidOperationException(ConfigurationErrors.TooShort(SectionName, nameof(SigningKey), MinSigningKeyLength));
        if (ExpiryMinutes <= 0)
            throw new InvalidOperationException(ConfigurationErrors.MissingValue(SectionName, nameof(ExpiryMinutes)));
    }
}

/// <summary>Claim names used in issued tokens (short JWT names, inbound claim mapping is disabled).</summary>
public static class AppClaims
{
    public const string UserId = "sub";
    public const string Name = "name";
    public const string Email = "email";
    public const string FullName = "full_name";
    public const string Role = "role";
    public const string DepartmentId = "department_id";
    public const string Permission = "permission";
}
