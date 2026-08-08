using DigiTask.Core.Enum;

namespace DigiTask.Core.Entities
{
    public class NotificationEntity
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public RoleType UserRole { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        public bool IsRead { get; set; } = false;
        public bool IsCleared { get; set; } = false;
        public DateTime? ClearedAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public NotificationType Type { get; set; }

        public int? RelatedEntityId { get; set; }
    }
}