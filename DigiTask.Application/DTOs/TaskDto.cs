
using DigiTask.Core.Enum;
using System.Text.Json.Serialization;

namespace DigiTask.Application.DTOs
{
    public class TaskDto
    {
        public int Id { get; set; }

        public required string TaskName { get; set; }

        public DepartmentType Department { get; set; }

        //public int AssignedToId { get; set; }
        public List<int> AssignedToIds { get; set; } = new();


        //public string AssignedToName { get; set; } = string.Empty;
        public List<string> AssignedToNames { get; set; } = new();

        public int AssignedById { get; set; }

        public string AssignedByName { get; set; } = string.Empty;

        public DateTime Deadline { get; set; }

        public PriorityType Priority { get; set; }

        public required string Description { get; set; }

        public TaskStatusType Status { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? StartedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        [JsonIgnore]
        public double? WorkedHours { get; set; }
        //public string? WorkedHours { get; set; }

        public string? WorkedTime { get; set; }

        public List<TaskAttachmentDto> Attachments { get; set; }
            = new();

        public List<SubTaskDto> SubTasks { get; set; } = new();

        public List<TaskActivityDto> Activities { get; set; } = new();
    }

    public class CreateTaskDto
    {
        public required string TaskName { get; set; }

        public DepartmentType Department { get; set; }

        //public int AssignedToId { get; set; }
        public List<int> AssignedToIds { get; set; } = new();

        public DateTime Deadline { get; set; }

        public PriorityType Priority { get; set; }

        public required string Description { get; set; }
    }

    public class UpdateTaskDto
    {
        public int Id { get; set; }

        public string? TaskName { get; set; }

        public DepartmentType? Department { get; set; }

        public int? AssignedToId { get; set; }

        public DateTime? Deadline { get; set; }

        public PriorityType? Priority { get; set; }

        public string? Description { get; set; }
    }
}