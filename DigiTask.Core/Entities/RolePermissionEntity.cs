using DigiTask.Core.Enum;

namespace DigiTask.Core.Entities
{
    public class RolePermissionEntity
    {
        public int Id { get; set; }

        public RoleType Role { get; set; }

        public int PermissionId { get; set; }

        public PermissionEntity Permission { get; set; } = null!;
    }
}