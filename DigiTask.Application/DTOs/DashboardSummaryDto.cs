namespace DigiTask.Application.DTOs
{
    public class DashboardSummaryDto
    {
        public int TotalEmployees { get; set; }

        public int TotalTasks { get; set; }

        public int ActiveTasks { get; set; }

        public int CompletedTasks { get; set; }

        //public int PendingTasks { get; set; }
        //public int HighPriorityTasks { get; set; }
        public int HighPriorityOverdueTasks { get; set; }

        public int OverdueTasks { get; set; }

        public double CompletionPercentage { get; set; }
    }
}