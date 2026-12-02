
using DigiTask.Core.Enum;
using System.Text.Json.Serialization;

namespace DigiTask.Application.DTOs
{
    public class SubTaskDto
    {
        public int Id { get; set; }

        public int TaskId { get; set; }

        public string SubTaskName { get; set; } = string.Empty;

        public int AssignedToId { get; set; }

        public string AssignedToName { get; set; } = string.Empty;

        public DateTime Deadline { get; set; }

        public bool DeadlineHasTime { get; set; } = true;

        public PriorityType Priority { get; set; }

        public string Description { get; set; } = string.Empty;

        public TaskStatusType Status { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? StartedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        [JsonIgnore]
        public double? WorkedHours { get; set; }

        public string? WorkedTime { get; set; }
        public string? WorkingHours { get; set; }

        public List<SubTaskActivityDto> Activities { get; set; } = new();
    }

    public class CreateSubTaskDto
    {
        public int TaskId { get; set; }

        public string SubTaskName { get; set; } = string.Empty;

        public int AssignedToId { get; set; }

        public DateTime Deadline { get; set; }

        public bool DeadlineHasTime { get; set; } = true;

        public PriorityType Priority { get; set; }

        public string Description { get; set; } = string.Empty;
    }

    public class UpdateSubTaskDto
    {
        public int Id { get; set; }

        public string? SubTaskName { get; set; }

        public int? AssignedToId { get; set; }

        public DateTime? Deadline { get; set; }

        public bool? DeadlineHasTime { get; set; }

        public PriorityType? Priority { get; set; }

        public string? Description { get; set; }

        public TaskStatusType? Status { get; set; }
    }
}