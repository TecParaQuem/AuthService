using AuthService.Application.DTOs;

namespace AuthService.Application.Interfaces
{
    public interface ITokenService
    {
        string GenerateAccessToken(UserTokenPayloadDto user);
        string GenerateRefreshToken();
        Task<RefreshTokenResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request, string currentRefreshToken);
    }
}
