using System;

namespace PurchaseManagement.Shared.DTOs.Auth
{
    public class CurrentUserResponse
    {
        public int UserId { get; set; }

        public int RoleId { get; set; }

        public string Role { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;
    }
}