using AuthService.Application.DTOs;

namespace AuthService.Application.Interfaces
{
    public interface IAuthService
    {
        Task<(bool Success, string Message)> RegisterUser(RegisterUserRequestDto request);
        Task<(bool Success, RefreshTokenResponseDto Token, string Message)> LoginUser(LoginRequestDto request);
        Task<RefreshTokenResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request);
    }
}