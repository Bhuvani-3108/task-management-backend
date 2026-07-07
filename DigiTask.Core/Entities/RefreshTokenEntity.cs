using DigiTask.Core.Enum;

namespace DigiTask.Core.Entities
{
    public class RefreshTokenEntity
    {
        public long Id { get; set; }
        public int UserId { get; set; } // Generic ID for Admin or Employee
        public RoleType Role { get; set; }
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public bool IsRevoked { get; set; } = false;
    }
}
