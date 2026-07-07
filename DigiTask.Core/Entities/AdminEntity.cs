using DigiTask.Core.Enum;

namespace DigiTask.Core.Entities
{
    public class AdminEntity
    {
        public int Id { get; set; }

        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public RoleType Role { get; set; } = RoleType.SuperAdmin;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
