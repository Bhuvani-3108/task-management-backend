using DigiTask.Core.Enum;

namespace DigiTask.Core.Entities
{
    public class TaskEntity
    {
        public int Id { get; set; }

        public string TaskName { get; set; } = string.Empty;

        public int Department { get; set; }

        public int AssignedToId { get; set; }

        public EmployeeEntity AssignedTo { get; set; } = null!;

        public int AssignedById { get; set; }

        public RoleType AssignedByRole { get; set; }

        public EmployeeEntity AssignedBy { get; set; } = null!;

        public DateTime Deadline { get; set; }

        public bool DeadlineHasTime { get; set; } = true;

        public PriorityType Priority { get; set; }

        public string Description { get; set; } = string.Empty;

        public TaskStatusType Status { get; set; } = TaskStatusType.ToDo;

        public DateTime CreatedAt { get; set; }

        public DateTime? StartedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        public double? WorkedHours { get; set; }
        public bool IsDeleted { get; set; } = false;

        public DateTime? DeletedAt { get; set; }

        public ICollection<TaskAttachment> Attachments { get; set; }
            = new List<TaskAttachment>();

        public ICollection<SubTaskEntity> SubTasks { get; set; }
    = new List<SubTaskEntity>();

        public ICollection<TaskAssignee> TaskAssignees { get; set; }
    = new List<TaskAssignee>();


        public ICollection<TaskActivityEntity> Activities { get; set; }
    = new List<TaskActivityEntity>();

    }
}