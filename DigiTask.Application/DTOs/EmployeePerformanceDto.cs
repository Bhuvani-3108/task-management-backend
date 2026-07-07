namespace DigiTask.Application.DTOs
{
    public class EmployeePerformanceDto
    {
        public int? EmployeeId { get; set; }

        public string EmployeeName { get; set; } = string.Empty;

        public int AssignedTasks { get; set; }

        public int CompletedTasks { get; set; }

        public int OverdueTasks { get; set; }

        public int UnassignedTasks { get; set; }
    }
}