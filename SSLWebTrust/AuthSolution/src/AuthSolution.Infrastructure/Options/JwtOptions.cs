namespace AuthSolution.Infrastructure.Options;

public class JwtOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty; // Symmetric key
    public int AccessTokenMinutes { get; set; } = 60; // Access token TTL
    public int RefreshTokenDays { get; set; } = 14; // Refresh token TTL
}
