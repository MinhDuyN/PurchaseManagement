using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using PurchaseManagement.Shared.DTOs.Auth;

namespace PurchaseManagement.Core.Interfaces.Services
{
    public interface IAuthService
    {
        // Business

        Task<UserResponse> RegisterAsync(RegisterRequest request);

        Task<LoginResponse> LoginAsync(LoginRequest request);

        Task<LoginResponse> RefreshTokenAsync(
            RefreshTokenRequest request);

        Task LogoutAsync(RefreshTokenRequest request);

        Task<CurrentUserResponse> GetCurrentUserAsync(ClaimsPrincipal user);

        // JWT Utility

        string GenerateAccessToken(
            int userId,
            int roleId,
            string roleName,
            string email);

        string GenerateRefreshToken();

        string HashRefreshToken(string refreshToken);

    }


}
