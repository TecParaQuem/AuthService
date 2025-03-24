using AuthService.Application.DTOs;

namespace AuthService.Application.Interfaces
{
    public interface IAuthService
    {
        Task<(bool Success, string Message)> RegisterUser(AuthRequestDto request);
        Task<(bool Success, RefresshTokenResponseDto Token, string Message)> LoginUser(AuthRequestDto request);
        Task<RefresshTokenResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request);
    }
}