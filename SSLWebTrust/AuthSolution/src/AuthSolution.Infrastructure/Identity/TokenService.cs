using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AuthSolution.Application.Common;
using AuthSolution.Application.Identity;
using AuthSolution.Domain.Entities;
using AuthSolution.Infrastructure.Common;
using AuthSolution.Infrastructure.Data;
using AuthSolution.Infrastructure.Identity;
using AuthSolution.Infrastructure.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AuthSolution.Infrastructure.Identity;

public class TokenService : ITokenService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;
    private readonly JwtOptions _jwtOptions;
    private readonly IDateTimeProvider _clock;

    public TokenService(UserManager<ApplicationUser> userManager, ApplicationDbContext db, IOptions<JwtOptions> jwtOptions, IDateTimeProvider clock)
    {
        _userManager = userManager;
        _db = db;
        _jwtOptions = jwtOptions.Value;
        _clock = clock;
    }

    public async Task<TokenPair> GenerateTokensAsync(ApplicationUser user, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        var jti = Guid.NewGuid().ToString();
        var authClaims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Jti, jti),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id)
        };

        var roles = await _userManager.GetRolesAsync(user);
        authClaims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Key));
        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: authClaims,
            notBefore: now.UtcDateTime,
            expires: now.AddMinutes(_jwtOptions.AccessTokenMinutes).UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            Token = GenerateSecureToken(),
            ExpiresAt = now.AddDays(_jwtOptions.RefreshTokenDays),
            CreatedAt = now,
            JwtId = jti,
            IsRevoked = false
        };

        _db.RefreshTokens.Add(refreshToken);
        await _db.SaveChangesAsync(ct);

        return new TokenPair(accessToken, refreshToken.Token, token.ValidTo, jti);
    }

    public async Task<TokenPair?> RefreshAsync(string userId, string refreshToken, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        var rt = await _db.RefreshTokens.AsTracking().FirstOrDefaultAsync(x => x.UserId == userId && x.Token == refreshToken, ct);
        if (rt is null || rt.IsRevoked || rt.ExpiresAt <= now)
        {
            return null;
        }

        // Rotate refresh token
        rt.IsRevoked = true;
        rt.RevokedAt = now;
        var newRt = new RefreshToken
        {
            UserId = userId,
            Token = GenerateSecureToken(),
            ExpiresAt = now.AddDays(_jwtOptions.RefreshTokenDays),
            CreatedAt = now,
            JwtId = rt.JwtId
        };
        _db.RefreshTokens.Add(newRt);

        var user = await _userManager.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return null;

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Key));
        var jti = Guid.NewGuid().ToString();
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Jti, jti),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id)
        };
        var roles = await _userManager.GetRolesAsync(user);
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var jwt = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: now.AddMinutes(_jwtOptions.AccessTokenMinutes).UtcDateTime,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );
        var accessToken = new JwtSecurityTokenHandler().WriteToken(jwt);

        await _db.SaveChangesAsync(ct);
        return new TokenPair(accessToken, newRt.Token, jwt.ValidTo, jti);
    }

    public async Task RevokeJwtAsync(string jti, string userId, string? reason = null, CancellationToken ct = default)
    {
        var exists = await _db.RevokedJwts.AnyAsync(x => x.Jti == jti, ct);
        if (exists) return;
        _db.RevokedJwts.Add(new RevokedJwt { Jti = jti, UserId = userId, RevokedAt = _clock.UtcNow, Reason = reason });
        await _db.SaveChangesAsync(ct);
    }

    private static string GenerateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }
}
