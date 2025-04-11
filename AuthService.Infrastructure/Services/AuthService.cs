using System.Net;
using System.Web;
using AuthService.Application.DTOs;
using AuthService.Application.Interfaces;
using AuthService.Common.Exceptions;
using AuthService.Common.Logging;
using AuthService.Common.Security;
using AuthService.Domain.Entities;
using AuthService.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace AuthService.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IConfiguration _config;
        private readonly ILogHelper<AuthService> _log;
        private readonly ILoginAttemptService _attemptService;
        private readonly ITokenService _tokenService;
        private readonly IEmailService _emailService;
        private readonly ILoginAuditService _loginAuditService;
        private readonly IHttpContextAccessor _httpContextAccessor;


        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IConfiguration config,
            ILogHelper<AuthService> log,
            ILoginAttemptService attemptService,
            ITokenService tokenService,
            IEmailService emailService,
            ILoginAuditService loginAuditService,
            IHttpContextAccessor httpContextAccessor)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _config = config;
            _log = log;
            _attemptService = attemptService;
            _tokenService = tokenService;
            _emailService = emailService;
            _loginAuditService = loginAuditService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<(bool Success, string Message)> RegisterUser(RegisterUserRequestDto request)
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


        public async Task<(bool Success, RefreshTokenResponseDto Token, string Message)> LoginUser(LoginRequestDto request)
        {
            var (ip, requestId) = GetRequestInfo();

            if (await _attemptService.IsBlockedAsync(request.Email)){
               
                await _loginAuditService.LogFailedAttemptAsync(
                    request.Email,
                    "Usuário temporariamente bloqueado via Redis",                 
                    ip,
                    requestId
               );

                throw new TooManyAttemptsException();
            }

            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                await _loginAuditService.LogFailedAttemptAsync(
                   request.Email,
                   "Usuário não encontrado",
                   ip,
                   requestId
                );
                await _attemptService.IncrementAsync(request.Email);
                throw new InvalidCredentialsException();
            }

            if (await _userManager.IsLockedOutAsync(user))
            {
                await _loginAuditService.LogFailedAttemptAsync(
                   request.Email,
                   "Usuário bloqueado via Identity",
                   ip,
                   requestId
              );
                throw new UserLockedException();
            }

            var result = await _signInManager.PasswordSignInAsync(user, request.Password, false, false);
            if (!result.Succeeded)
            {
                // Incrementa contador de falhas
                await _attemptService.IncrementAsync(request.Email);
                await _userManager.AccessFailedAsync(user);

                await _loginAuditService.LogFailedAttemptAsync(
                   request.Email,
                   "Senha incorreta",
                   ip,
                   requestId
                );
                throw new InvalidCredentialsException();
            }

            await _attemptService.ResetAsync(request.Email);
            await _userManager.ResetAccessFailedCountAsync(user);
            _log.Info("Login bem-sucedido: {Email}", request.Email);

            var token = _tokenService.GenerateAccessToken(new UserTokenPayloadDto
            {
                Id = user.Id,
                Email = user.Email
            });

            var refreshToken = _tokenService.GenerateRefreshToken();

            user.RefreshToken = HashHelper.Sha256(refreshToken);
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(7);
            await _userManager.UpdateAsync(user);

            var tokenResponte = new RefreshTokenResponseDto
            {
                AccessToken = token,
                RefreshToken = refreshToken
            };

            return (true, tokenResponte, "Usuário autenticado com sucesso");          
        }

        public async Task<RefreshTokenResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request)
        {
            return await _tokenService.RefreshTokenAsync(request, request.RefreshToken);
        }

        public async Task<(bool Success, string Message)> ForgotPasswordAsync(ForgotPasswordRequestDto request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
                return (false, "E-mail não encontrado.");

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebUtility.UrlEncode(token);

            var frontendUrl = _config["Frontend:BaseUrl"];
            var resetLinkUrl = $"{frontendUrl}/reset-password?email={user.Email}&token={HttpUtility.UrlEncode(encodedToken)}";

            await _emailService.SendPasswordResetEmailAsync(user.Email, resetLinkUrl);

            _log.Info("Token de redefinição gerado para: {Email} - URL: {Url}", user.Email, resetLinkUrl);

            return (true, "Se o e-mail estiver cadastrado, um link de redefinição será enviado.");
        }

        public async Task<(bool Success, string Message)> ResetPasswordAsync(ResetPasswordRequestDto request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
                return (false, "Token inválido ou expirado.");

            var result = await _userManager.ResetPasswordAsync(user, WebUtility.UrlDecode(request.Token), request.NewPassword);

            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                _log.Warn("Falha ao redefinir senha para {Email}: {Errors}", request.Email, errors);
                return (false, $"Erro: {errors}");
            }

            _log.Info("Senha redefinida com sucesso para: {Email}", request.Email);
            return (true, "Senha redefinida com sucesso.");
        }

        private (string Ip, string RequestId) GetRequestInfo()
        {
            var context = _httpContextAccessor.HttpContext;

            var ip = context?.Connection?.RemoteIpAddress?.ToString() ?? "unknown";
            var requestId = context?.Request?.Headers["X-Request-ID"].ToString() ?? Guid.NewGuid().ToString();

            return (ip, requestId);
        }

    }
}
