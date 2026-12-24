using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Shared.DTOs.Auth;
using PurchaseManagement.Shared.Responses;

namespace PurchaseManagement.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : Controller
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<IActionResult> Register(RegisterRequest request)
        {
            var result = await _authService.RegisterAsync(request);

            return Ok(ApiResponse<UserResponse>.SuccessResponse(result));
        }

        [HttpPost("login")]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            var result = await _authService.LoginAsync(request);

            return Ok(ApiResponse<LoginResponse>.SuccessResponse(result));
        }

        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshToken(RefreshTokenRequest request)
        {
            var result = await _authService.RefreshTokenAsync(request);

            return Ok(ApiResponse<LoginResponse>.SuccessResponse(
                result,
                "Refresh token successfully."));
        }

        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout(RefreshTokenRequest request)
        {
            await _authService.LogoutAsync(request);

            return Ok(ApiResponse<object>.SuccessResponse(null,"Logout successfully."));
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me()
        {
            var result =await _authService.GetCurrentUserAsync(User);

            return Ok(ApiResponse<CurrentUserResponse>.SuccessResponse(result,"Current user retrieved successfully."));
        }
    }
}
