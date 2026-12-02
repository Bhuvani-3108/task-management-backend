using DigiTask.Core.Enum;

namespace DigiTask.Application.DTOs
{
    public class RecentTaskDto
    {
        public int TaskId { get; set; }

        public string TaskName { get; set; } = string.Empty;

        public List<string> AssignedTo { get; set; } = new();

        public string AssignedBy { get; set; } = string.Empty;
        public int AssignedById { get; set; }

        public RoleType AssignedByRole { get; set; }

        public DateTime Deadline { get; set; }

        public bool DeadlineHasTime { get; set; } = true;

        public PriorityType Priority { get; set; }

        public TaskStatusType Status { get; set; }

        public DateTime? CompletedAt { get; set; }

        public DateTime CreatedAt { get; set; }

        public string? WorkingHours { get; set; }
        public string? WorkedTime { get; set; }
    }
}