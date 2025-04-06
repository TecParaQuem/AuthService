using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AuthService.Application.DTOs;
using AuthService.Application.Interfaces;
using AuthService.Common.Logging;
using AuthService.Common.Security;
using AuthService.Common.Settings;
using AuthService.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;


namespace AuthService.Infrastructure.Services;

public class TokenService : ITokenService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtSettings _jwt;
    private readonly ILogHelper<TokenService> _log;

    public TokenService(
        UserManager<ApplicationUser> userManager,
        IOptions<JwtSettings> jwtOptions,
        ILogHelper<TokenService> log)
    {
        _userManager = userManager;
        _jwt = jwtOptions.Value;
        _log = log;
    }

    public string GenerateAccessToken(UserTokenPayloadDto user)
    {
        var rawKey = _jwt.Key ?? throw new Exception("JWT__KEY não configurada");

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(rawKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: credentials);

        _log.Info("Token JWT gerado para usuário: {Email}", user.Email);

        return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
    }

    public string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        var plainToken = Convert.ToBase64String(randomNumber);
        return plainToken;
    }

    public async Task<RefreshTokenResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request, string currentRefreshToken)
    {
        var hashedRefreshToken = HashHelper.Sha256(currentRefreshToken);

        var user = await _userManager.Users.SingleOrDefaultAsync(u =>
            u.RefreshToken == hashedRefreshToken &&
            u.RefreshTokenExpiryTime > DateTime.UtcNow);

        if (user == null)
        {
            _log.Warn("Tentativa de refresh com token inválido ou expirado.");
            throw new SecurityTokenException("Token inválido ou expirado");
        }

        var newAccessToken = GenerateAccessToken(new UserTokenPayloadDto
        {
            Id = user.Id,
            Email = user.Email
        });

        var newPlainRefreshToken = GenerateRefreshToken();
        var newHashedRefreshToken = HashHelper.Sha256(newPlainRefreshToken);

        user.RefreshToken = newHashedRefreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
        await _userManager.UpdateAsync(user);

        _log.Info("Refresh token rotativo aplicado com sucesso para: {Email}", user.Email);

        return new RefreshTokenResponseDto
        {
            AccessToken = newAccessToken,
            RefreshToken = newPlainRefreshToken
        };
    }
}
