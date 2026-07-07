public class TaskStatusOverviewDto
{
    public int TotalTasks { get; set; }

    public int InProgressTasks { get; set; }
    public double InProgressPercentage { get; set; }

    public int CompletedTasks { get; set; }
    public double CompletedPercentage { get; set; }

    public int PendingTasks { get; set; }
    public double PendingPercentage { get; set; }

    public int OverdueTasks { get; set; }
    public double OverduePercentage { get; set; }
}