using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using PurchaseManagement.Core.Interfaces.Services;

namespace PurchaseManagement.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? UserId =>
        int.TryParse(
            _httpContextAccessor.HttpContext?.User.FindFirst("userId")?.Value,
            out var id)
            ? id
            : null;

    public int? RoleId =>
        int.TryParse(
            _httpContextAccessor.HttpContext?.User.FindFirst("roleId")?.Value,
            out var id)
            ? id
            : null;

    public string? RoleName =>
        _httpContextAccessor.HttpContext?.User.FindFirst("roleName")?.Value;
}