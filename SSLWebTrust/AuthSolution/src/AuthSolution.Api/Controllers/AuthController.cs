using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AuthSolution.Application.Identity;
using AuthSolution.Infrastructure.Data;
using AuthSolution.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuthSolution.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ITokenService _tokenService;
    private readonly ApplicationDbContext _db;

    public AuthController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, ITokenService tokenService, ApplicationDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
        _db = db;
    }

    public record RegisterRequest(string Email, string Password);
    public record LoginRequest(string Email, string Password);
    public record TokenResponse(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt, string JwtId);
    public record RefreshRequest(string UserId, string RefreshToken);

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var user = new ApplicationUser { UserName = request.Email, Email = request.Email, EmailConfirmed = true };
        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded) return BadRequest(result.Errors);
        var tokens = await _tokenService.GenerateTokensAsync(user);
        return Ok(new TokenResponse(tokens.AccessToken, tokens.RefreshToken, tokens.ExpiresAt, tokens.JwtId));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _userManager.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        if (user is null) return Unauthorized();
        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid) return Unauthorized();
        var tokens = await _tokenService.GenerateTokensAsync(user);
        return Ok(new TokenResponse(tokens.AccessToken, tokens.RefreshToken, tokens.ExpiresAt, tokens.JwtId));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
    {
        var tokens = await _tokenService.RefreshAsync(request.UserId, request.RefreshToken);
        if (tokens is null) return Unauthorized();
        return Ok(new TokenResponse(tokens.AccessToken, tokens.RefreshToken, tokens.ExpiresAt, tokens.JwtId));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti) ?? string.Empty;
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(jti)) return BadRequest();

        await _tokenService.RevokeJwtAsync(jti, userId, "logout");

        return Ok(new { message = "Logged out" });
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        return Ok(new
        {
            sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub),
            name = User.Identity?.Name,
            email = User.FindFirstValue(JwtRegisteredClaimNames.Email),
            roles = User.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).ToArray()
        });
    }
}
