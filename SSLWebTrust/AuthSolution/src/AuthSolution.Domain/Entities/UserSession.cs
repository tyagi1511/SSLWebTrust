namespace AuthSolution.Domain.Entities;

public class UserSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string UserId { get; set; } = string.Empty;
    public DateTimeOffset LoginAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LogoutAt { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public Guid? RefreshTokenId { get; set; }
    public string? JwtId { get; set; }
}
