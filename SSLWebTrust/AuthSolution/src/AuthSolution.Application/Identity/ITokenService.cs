using AuthSolution.Infrastructure.Identity;

namespace AuthSolution.Application.Identity;

public record TokenPair(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt, string JwtId);

public interface ITokenService
{
    Task<TokenPair> GenerateTokensAsync(ApplicationUser user, CancellationToken ct = default);
    Task<TokenPair?> RefreshAsync(string userId, string refreshToken, CancellationToken ct = default);
    Task RevokeJwtAsync(string jti, string userId, string? reason = null, CancellationToken ct = default);
}
