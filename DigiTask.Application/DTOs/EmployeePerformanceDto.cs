using DigiTask.Core.Enum;
using System.Collections.Generic;

namespace DigiTask.Application.DTOs
{
    public class MonthlyTimelineItemDto
    {
        public string Month { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public int Assigned { get; set; }
        public int Completed { get; set; }
        public int Overdue { get; set; }
        public int Score { get; set; }
    }

    public class EmployeePerformanceDto
    {
        public int? EmployeeId { get; set; }
        public int? Id => EmployeeId;

        public string EmployeeName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        public DepartmentType? Department { get; set; }
        public int? DepartmentId => (int?)Department;
        public string DepartmentName { get; set; } = string.Empty;

        public string Designation { get; set; } = string.Empty;
        public string? ProfilePictureUrl { get; set; }
        public string AvatarColor { get; set; } = "#1e3a8a";

        public int AssignedTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int DoneOnTime { get; set; }
        public int OverdueTasks { get; set; }
        public int UnassignedTasks { get; set; }

        public int CompletionRate { get; set; }
        public int CalculatedScore { get; set; }
        public bool IsAvailable { get; set; }

        public string ScoreDelta { get; set; } = "+1.2 vs previous";
        public string DeltaType { get; set; } = "up";

        public List<MonthlyTimelineItemDto> MonthlyTimeline { get; set; } = new();
    }
}
