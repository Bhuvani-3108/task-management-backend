using DigiTask.Core.Enum;

namespace DigiTask.Application.DTOs
{
    public class UpdateRolePermissionDto
    {
        public RoleType Role { get; set; }

        public List<int> PermissionIds { get; set; } = new();
    }
}