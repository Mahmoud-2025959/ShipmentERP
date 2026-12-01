namespace ShipmentERP.Infrastructure.Identity;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ShipmentERP";
    public string Audience { get; set; } = "ShipmentERP.Clients";

    /// <summary>HMAC-SHA256 key, at least 32 characters. Comes from user-secrets / environment in real deployments.</summary>
    public string SigningKey { get; set; } = default!;

    public int ExpiryMinutes { get; set; } = 120;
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
