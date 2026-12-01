using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
namespace DigiTask.Core.Entities
{
    public class SubTaskEntity
    {
        public int Id { get; set; }

        public int TaskId { get; set; }

        public TaskEntity Task { get; set; } = null!;

        public string SubTaskName { get; set; } = string.Empty;

        public int AssignedToId { get; set; }

        public EmployeeEntity AssignedTo { get; set; } = null!;

        public int AssignedById { get; set; }

        public RoleType AssignedByRole { get; set; }

        public DateTime Deadline { get; set; }

        public bool DeadlineHasTime { get; set; } = true;

        public PriorityType Priority { get; set; }

        public string Description { get; set; } = string.Empty;

        public TaskStatusType Status { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? StartedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        public double WorkedHours { get; set; }

        public bool IsDeleted { get; set; }

        public DateTime? DeletedAt { get; set; }
        public ICollection<SubTaskActivityEntity> Activities { get; set; }
    = new List<SubTaskActivityEntity>();
    }
}