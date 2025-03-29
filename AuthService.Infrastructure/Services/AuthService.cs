using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AuthService.Application.DTOs;
using AuthService.Application.Interfaces;
using AuthService.Common.Logging;
using AuthService.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace AuthService.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IConfiguration _config;
        private readonly ILogHelper<AuthService> _log;
        private readonly ILoginAttemptService _attemptService;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IConfiguration config,
            ILogHelper<AuthService> log,
            ILoginAttemptService attemptService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _config = config;
            _log = log;
            _attemptService = attemptService;
        }

        public async Task<(bool Success, string Message)> RegisterUser(RegisterUserRequestDto request)
        {
            try
            {
                var existingUser = await _userManager.FindByEmailAsync(request.Email);
                if (existingUser != null)
                {
                    _log.Warn("Tentativa de registro com email já existente: {Email}", request.Email);
                    return (false, "Usuário já existe.");
                }

                var user = new ApplicationUser
                {                    
                    Email = request.Email,
                    UserName = request.UserName,
                };

                var result = await _userManager.CreateAsync(user, request.Password);

                if (!result.Succeeded)
                {
                    var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                    _log.Warn("Falha ao registrar usuário: {Email} - Erros: {Errors}", request.Email, errors);
                    return (false, $"Falha ao registrar usuário: {errors}");
                }

                _log.Info("Usuário registrado com sucesso: {Email}", request.Email);
                return (true, "Usuário registrado com sucesso.");
            }
            catch (Exception ex)
            {
                _log.Error("Erro interno ao registrar usuário: {Email}", ex, request.Email);
                return (false, $"Erro interno ao registrar usuário: {ex.Message}");
            }
        }


        public async Task<(bool Success, RefresshTokenResponseDto Token, string Message)> LoginUser(LoginRequestDto request)
        {
            try
            {
                if (await _attemptService.IsBlockedAsync(request.Email))
                {
                    _log.Warn("Usuário bloqueado temporariamente via Redis: {Email}", request.Email);
                    return (false, null, "Muitas tentativas. Tente novamente mais tarde.");
                }

                var user = await _userManager.FindByEmailAsync(request.Email);
                if (user == null)
                {
                    _log.Warn("Tentativa de login com email inválido: {Email}", request.Email);
                    await _attemptService.IncrementAsync(request.Email);
                    return (false, null, "Email incorreto!");
                }

                // Verifica se usuário está bloqueado
                if (await _userManager.IsLockedOutAsync(user))
                {
                    _log.Warn("Usuário bloqueado: {Email}", request.Email);
                    return (false, null, "Usuário temporariamente bloqueado. Tente novamente mais tarde.");
                }

                var result = await _signInManager.PasswordSignInAsync(user, request.Password, false, false);
                if (!result.Succeeded)
                {
                    // Incrementa contador de falhas
                    await _attemptService.IncrementAsync(request.Email);
                    await _userManager.AccessFailedAsync(user);

                    _log.Warn("Senha incorreta para usuário: {Email} (Tentativas: {Count})", request.Email, user.AccessFailedCount + 1);

                    return (false, null, "Senha incorreta!");
                }

                await _attemptService.ResetAsync(request.Email);
                await _userManager.ResetAccessFailedCountAsync(user);
                _log.Info("Login bem-sucedido: {Email}", request.Email);

                var token = GenerateJwtToken(user);
                var refreshToken = GenerateRefreshToken();

                user.RefreshToken = refreshToken;
                user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
                await _userManager.UpdateAsync(user);

                var tokenResponte = new RefresshTokenResponseDto
                {
                    AccessToken = token,
                    RefreshToken = refreshToken
                };

                return (true, tokenResponte, "Usuário autenticado com sucesso");
            }
            catch (Exception ex)
            {
                _log.Error("Erro ao autenticar o usuário: {Email}", ex, request.Email);
                return (false, null, "Erro interno ao tentar fazer login.");
            }
        }

        private string GenerateJwtToken(ApplicationUser user)
        {
            try
            {
                var claims = new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, user.Id),
                    new Claim(JwtRegisteredClaimNames.Email, user.Email),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
                };

                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));
                var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

                var tokenDescriptor = new JwtSecurityToken(
                    claims: claims,
                    expires: DateTime.UtcNow.AddHours(2),
                    signingCredentials: credentials);

                _log.Info("Token JWT gerado para usuário: {Email}", user.Email);

                return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
            }
            catch (Exception ex)
            {
                _log.Error("Erro ao gerar token JWT para o usuário: {Email}", ex, user.Email);
                throw new ApplicationException("Erro ao gerar token JWT", ex);
            }
        }

        public async Task<RefresshTokenResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request)
        {
            try
            {
                var user = await _userManager.Users.FirstOrDefaultAsync(u =>
                    u.RefreshToken == request.RefreshToken && u.RefreshTokenExpiryTime > DateTime.UtcNow);

                if (user == null || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
                {
                    _log.Warn("Tentativa de uso de refresh token inválido ou expirado.");
                    throw new SecurityTokenException("Token inválido ou expirado");
                }

                var newAccessToken = GenerateJwtToken(user);
                var newRefreshToken = GenerateRefreshToken();

                user.RefreshToken = newRefreshToken;
                user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
                await _userManager.UpdateAsync(user);

                _log.Info("Refresh token renovado com sucesso para: {Email}", user.Email);

                return new RefresshTokenResponseDto
                {
                    AccessToken = newAccessToken,
                    RefreshToken = newRefreshToken
                };
            }
            catch (Exception ex)
            {
                _log.Error("Erro ao renovar o refresh token.", ex);
                throw new ApplicationException("Erro ao renovar o refresh token", ex);
            }
        }

        private string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }


    }

}
