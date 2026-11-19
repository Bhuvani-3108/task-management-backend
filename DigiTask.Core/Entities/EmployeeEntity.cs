using DigiTask.Core.Enum;
using System.Data;

namespace DigiTask.Core.Entities
{
    public class EmployeeEntity
    {
        public int Id { get; set; }

        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Designation { get; set; } = string.Empty;

        public DepartmentType Department { get; set; }

        public RoleType Role { get; set; }

        public GenderType? Gender { get; set; }

        public string PasswordHash { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; }
    
        public string PhoneNumber { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; }

        public ICollection<TaskEntity> AssignedTasks { get; set; }
    = new List<TaskEntity>();

        public ICollection<TaskEntity> CreatedTasks { get; set; }
            = new List<TaskEntity>();

        public ICollection<TaskAssignee> TaskAssignees { get; set; }
    = new List<TaskAssignee>();

        public DateTime UpdatedAt { get; set; }

        public ICollection<TaskActivityEntity> TaskActivities { get; set; }
    = new List<TaskActivityEntity>();

    }
}