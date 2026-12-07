using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PurchaseManagement.Core.Interfaces.Services
{
    public interface ICurrentUserService
    {
        int? UserId { get; }

        int? RoleId { get; }

        string? RoleName { get; }
    }
}
