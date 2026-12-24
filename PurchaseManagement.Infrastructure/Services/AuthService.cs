using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PurchaseManagement.Core.Entities;
using PurchaseManagement.Core.Interfaces;
using PurchaseManagement.Core.Interfaces.Services;
using PurchaseManagement.Shared.Configurations;
using PurchaseManagement.Shared.DTOs.Auth;
using PurchaseManagement.Shared.Exceptions;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace PurchaseManagement.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordService _passwordService;
    private readonly JwtSettings _jwtSettings;

    public AuthService(IUnitOfWork unitOfWork,IPasswordService passwordService,IOptions<JwtSettings> jwtOptions)
    {
        _unitOfWork = unitOfWork;
        _passwordService = passwordService;
        _jwtSettings = jwtOptions.Value;
    }

    public string GenerateAccessToken(
        int userId,
        int roleId,
        string roleName,
        string email)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim("userId", userId.ToString()),
            new Claim("roleId", roleId.ToString()),
            new Claim("roleName", roleName),
            new Claim(ClaimTypes.Role, roleName),
            new Claim(JwtRegisteredClaimNames.Email, email)
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_jwtSettings.Secret));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(
                _jwtSettings.AccessTokenMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        return Convert.ToBase64String(
            RandomNumberGenerator.GetBytes(64));
    }

    public string HashRefreshToken(string refreshToken)
    {
        var bytes = SHA256.HashData(
            Encoding.UTF8.GetBytes(refreshToken));

        return Convert.ToHexString(bytes);
    }


    public async Task<UserResponse> RegisterAsync(RegisterRequest request)
    {
        var emailExists =
        await _unitOfWork.Users.ExistsAsync(x => x.Email == request.Email);

        if (emailExists)
        {
            throw new ConflictException(
            "Email already exists.",
            "USER_EMAIL_EXISTS");
        }

        if (!await _unitOfWork.Users.RoleExistsAsync(request.RoleId))
        {
            throw new BusinessRuleException(
                "Role does not exist.",
                "USER_ROLE_NOT_FOUND");
        }

        var passwordHash =
        _passwordService.HashPassword(request.Password);

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email,
            PasswordHash = passwordHash,
            RoleId = request.RoleId,
            IsActive = true,
            CreatedDate = DateTime.UtcNow
        };
        await _unitOfWork.Users.AddAsync(user);

        await _unitOfWork.SaveChangesAsync();

        var savedUser = await _unitOfWork.Users.GetByEmailAsync(user.Email);

        if (savedUser is null)
        {
            throw new NotFoundException(
                "User was not found after registration.",
                "USER_NOT_FOUND");
        }

        return new UserResponse
        {
            Id = savedUser.Id,
            FullName = savedUser.FullName,
            Email = savedUser.Email,
            Role = savedUser.Role.Name
        };
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var user = await _unitOfWork.Users.GetByEmailAsync(request.Email);

        if (user is null)
        {
            throw new UnauthorizedException(
            "Email or password is incorrect.",
            "INVALID_CREDENTIALS");
        }

        if (!user.IsActive)
        {
            throw new ForbiddenException(
                "User account is inactive.",
                "USER_INACTIVE");
        }
        var isValidPassword = _passwordService.VerifyPassword(request.Password,user.PasswordHash);

        if (!isValidPassword)
        {
            throw new UnauthorizedException(
            "Email or password is incorrect.",
            "INVALID_CREDENTIALS");
        }


        var accessToken = GenerateAccessToken(
        user.Id,
        user.RoleId,
        user.Role.Name,
        user.Email);

        var refreshToken = GenerateRefreshToken();
        var refreshTokenHash = HashRefreshToken(refreshToken);
        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshTokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenDays),
            IsRevoked = false,
            CreatedDate = DateTime.UtcNow
        };

        await _unitOfWork.RefreshTokens.AddAsync(refreshTokenEntity);

        await _unitOfWork.SaveChangesAsync();

        return new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiredAt = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenMinutes),
            User = new UserResponse
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role.Name
            }
        };
    }

    public async Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest request)
    {
        var refreshTokenHash = HashRefreshToken(request.RefreshToken);

        var token = await _unitOfWork.RefreshTokens.GetByTokenHashAsync(refreshTokenHash);

        if (token is null)
        {
            throw new UnauthorizedException(
                "Refresh token is invalid.",
                "INVALID_REFRESH_TOKEN");
        }

        if (token.IsRevoked)
        {
            throw new UnauthorizedException(
                "Refresh token has been revoked.",
                "TOKEN_REVOKED");
        }
        if (token.ExpiresAt <= DateTime.UtcNow)
        {
            throw new UnauthorizedException(
                "Refresh token has expired.",
                "TOKEN_EXPIRED");
        }

        if (!token.User.IsActive)
        {
            throw new UnauthorizedException(
                "User account is inactive.",
                "USER_INACTIVE");
        }

        var accessToken = GenerateAccessToken(
            token.User.Id,
            token.User.RoleId,
            token.User.Role.Name,
            token.User.Email);

        var newRefreshToken = GenerateRefreshToken();

        var newRefreshTokenHash =
            HashRefreshToken(newRefreshToken);

        token.IsRevoked = true;

        var refreshTokenEntity = new RefreshToken
        {
            UserId = token.User.Id,
            TokenHash = newRefreshTokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(
                _jwtSettings.RefreshTokenDays),
            IsRevoked = false,
            CreatedDate = DateTime.UtcNow
        };

        await _unitOfWork.RefreshTokens
            .AddAsync(refreshTokenEntity);

        await _unitOfWork.SaveChangesAsync();

        return new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshToken,
            ExpiredAt = DateTime.UtcNow.AddMinutes(
                _jwtSettings.AccessTokenMinutes),
            User = new UserResponse
            {
                Id = token.User.Id,
                FullName = token.User.FullName,
                Email = token.User.Email,
                Role = token.User.Role.Name
            }
        };
    }

    public async Task LogoutAsync(RefreshTokenRequest request)
    {
        var refreshTokenHash =
            HashRefreshToken(request.RefreshToken);

        var token =
            await _unitOfWork.RefreshTokens
                .GetByTokenHashAsync(refreshTokenHash);

        // Idempotent: token không tồn tại hoặc đã revoke vẫn thành công
        if (token is null || token.IsRevoked)
        {
            return;
        }

        token.IsRevoked = true;

        await _unitOfWork.SaveChangesAsync();
    }

    public Task<CurrentUserResponse> GetCurrentUserAsync(
    ClaimsPrincipal user)
    {
        var response = new CurrentUserResponse
        {
            UserId = int.Parse(
                user.FindFirst("userId")!.Value),

            RoleId = int.Parse(
                user.FindFirst("roleId")!.Value),

            Role =
                user.FindFirst(ClaimTypes.Role)?.Value
                ?? string.Empty,

            Email =
                user.FindFirst(JwtRegisteredClaimNames.Email)?.Value
                ?? string.Empty
        };

        return Task.FromResult(response);
    }
}