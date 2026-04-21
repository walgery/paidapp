namespace AuthApi.Security;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "paidapp";
    public string Audience { get; set; } = "paidapp-client";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 30;
}
