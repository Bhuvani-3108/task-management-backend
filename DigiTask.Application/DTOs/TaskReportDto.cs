using DigiTask.Core.Enum;

namespace DigiTask.Application.DTOs
{
    public class TaskReportDto
    {
        public ReportPeriodSummaryDto Summary { get; set; } = new();
        public List<EmployeeReportItemDto> EmployeeReports { get; set; } = new();
        public List<MonthlyReportSummaryDto> MonthlyBreakdown { get; set; } = new();
    }

    public class ReportPeriodSummaryDto
    {
        public int TotalTasks { get; set; }
        public int TotalCompletedTasks { get; set; }
        public int CompletedOnTimeTasks { get; set; }
        public int CompletedOverdueTasks { get; set; }
        public int InProgressTasks { get; set; }
        public int PendingTasks { get; set; }
        public int PendingOverdueTasks { get; set; }
        public double OnTimeCompletionRate { get; set; }
        public double TotalWorkedHours { get; set; }
        public string FormattedTotalWorkedTime { get; set; } = string.Empty;
        public double AverageWorkedHoursPerTask { get; set; }
        public string FormattedAverageWorkedTime { get; set; } = string.Empty;
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string FilterLabel { get; set; } = string.Empty;
    }

    public class EmployeeReportItemDto
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public DepartmentType? Department { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public RoleType Role { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public string? ProfileImageUrl { get; set; }
        public int TotalAssigned { get; set; }
        public int CompletedCount { get; set; }
        public int CompletedOnTimeCount { get; set; }
        public int CompletedOverdueCount { get; set; }
        public int InProgressCount { get; set; }
        public int PendingCount { get; set; }
        public int PendingOverdueCount { get; set; }
        public double TotalWorkedHours { get; set; }
        public string FormattedWorkedTime { get; set; } = string.Empty;
        public double AverageWorkedHours { get; set; }
        public string FormattedAverageTime { get; set; } = string.Empty;
        public double OnTimeRate { get; set; }
        public string Rating { get; set; } = "Good";
        public List<ReportTaskDetailDto> Tasks { get; set; } = new();
    }

    public class ReportTaskDetailDto
    {
        public int TaskId { get; set; }
        public string TaskName { get; set; } = string.Empty;
        public PriorityType Priority { get; set; }
        public string PriorityName { get; set; } = string.Empty;
        public TaskStatusType Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime Deadline { get; set; }
        public DateTime? CompletedAt { get; set; }
        public double WorkedHours { get; set; }
        public string FormattedWorkedTime { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
        public bool IsOnTime { get; set; }
        public bool IsOverdue { get; set; }
    }

    public class MonthlyReportSummaryDto
    {
        public string MonthLabel { get; set; } = string.Empty;
        public int Month { get; set; }
        public int Year { get; set; }
        public int TotalTasks { get; set; }
        public int CompletedOnTime { get; set; }
        public int CompletedOverdue { get; set; }
        public int InProgress { get; set; }
        public double TotalWorkedHours { get; set; }
    }
}
