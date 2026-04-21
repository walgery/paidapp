namespace AuthApi.Data.Entities;

public sealed class LicenseGrant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Tier { get; set; } = "free";
    public string Source { get; set; } = "activation_code";
    public DateTimeOffset GrantedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RevokedAt { get; set; }
}
