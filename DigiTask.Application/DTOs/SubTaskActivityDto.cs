using DigiTask.Core.Enum;

namespace DigiTask.Application.DTOs
{
    public class SubTaskActivityDto
    {
        public int Id { get; set; }

        public SubTaskActivityType ActivityType { get; set; }

        public int ChangedById { get; set; }

        public string ChangedByName { get; set; } = string.Empty;

        public int? AssignedToId { get; set; }

        public string? AssignedToName { get; set; }

        public string OldValue { get; set; } = string.Empty;

        public string NewValue { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
    }
}