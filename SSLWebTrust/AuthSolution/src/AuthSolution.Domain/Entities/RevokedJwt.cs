namespace AuthSolution.Domain.Entities;

public class RevokedJwt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Jti { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public DateTimeOffset RevokedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? Reason { get; set; }
}
