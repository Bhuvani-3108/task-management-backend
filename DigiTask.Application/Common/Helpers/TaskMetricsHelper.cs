using DigiTask.Core.Entities;
using DigiTask.Core.Enum;

namespace DigiTask.Application.Common.Helpers
{
    public static class TaskMetricsHelper
    {
        public static void ApplyStatusTransition(TaskEntity task, TaskStatusType newStatus, DateTime now)
        {
            var oldStatus = task.Status;
            if (oldStatus == newStatus) return;

            bool isDone = IsTaskCompleted(newStatus);
            bool wasDone = IsTaskCompleted(oldStatus);
            bool isWorkResumed = (newStatus == TaskStatusType.InProgress);
            bool wasWorking = (oldStatus == TaskStatusType.InProgress);

            if (isWorkResumed)
            {
                // Starting or re-opening work session
                task.StartedAt = now;
                if (wasDone)
                {
                    task.CompletedAt = null;
                }
            }
            else if (isDone)
            {
                // Marking as completed (Done / Completed)
                task.CompletedAt = now;
                var sessionStart = task.StartedAt ?? task.CreatedAt;
                if (now > sessionStart)
                {
                    var sessionHours = (now - sessionStart).TotalHours;
                    task.WorkedHours = Math.Round((task.WorkedHours ?? 0) + sessionHours, 2);
                }
                task.StartedAt = null;
            }
            else if (wasWorking)
            {
                // Transitioning out of InProgress (e.g. to OnHold, Pending, ToDo)
                if (task.StartedAt.HasValue && now > task.StartedAt.Value)
                {
                    var sessionHours = (now - task.StartedAt.Value).TotalHours;
                    task.WorkedHours = Math.Round((task.WorkedHours ?? 0) + sessionHours, 2);
                }
                task.StartedAt = null;
            }

            task.Status = newStatus;
        }

        public static double CalculateTotalWorkingHours(TaskEntity task, DateTime? asOf = null)
        {
            var now = asOf ?? DateTime.UtcNow;
            double hours = task.WorkedHours ?? 0;

            // If currently in progress, add active ongoing session
            if (task.Status == TaskStatusType.InProgress && task.StartedAt.HasValue && now > task.StartedAt.Value)
            {
                hours += (now - task.StartedAt.Value).TotalHours;
            }
            else if (hours == 0)
            {
                // Fallback for existing historical data: inspect activity log
                if (task.Activities != null && task.Activities.Count > 0)
                {
                    var statusActivities = task.Activities
                        .Where(a => a.ActivityType == TaskActivityType.StatusChanged)
                        .OrderBy(a => a.CreatedAt)
                        .ToList();

                    if (statusActivities.Count > 0)
                    {
                        DateTime? sessionStart = null;
                        double recomputed = 0;

                        foreach (var act in statusActivities)
                        {
                            var newSt = act.NewValue;
                            if (newSt == nameof(TaskStatusType.InProgress))
                            {
                                sessionStart = act.CreatedAt;
                            }
                            else if ((newSt == nameof(TaskStatusType.Done) || newSt == nameof(TaskStatusType.Completed)) && sessionStart.HasValue)
                            {
                                recomputed += (act.CreatedAt - sessionStart.Value).TotalHours;
                                sessionStart = null;
                            }
                            else if (sessionStart.HasValue)
                            {
                                recomputed += (act.CreatedAt - sessionStart.Value).TotalHours;
                                sessionStart = null;
                            }
                        }

                        if (sessionStart.HasValue && task.Status == TaskStatusType.InProgress)
                        {
                            recomputed += (now - sessionStart.Value).TotalHours;
                        }

                        if (recomputed > 0) return Math.Round(recomputed, 2);
                    }
                }

                // If completed but no hours were logged
                if (IsTaskCompleted(task.Status))
                {
                    var finishDate = task.CompletedAt ?? task.Deadline;
                    if (finishDate > task.CreatedAt)
                    {
                        var totalSpan = (finishDate - task.CreatedAt).TotalHours;
                        return Math.Round(Math.Max(0.1, totalSpan), 2);
                    }
                }
            }

            return Math.Round(Math.Max(0, hours), 2);
        }

        public static bool IsTaskCompleted(TaskStatusType status) =>
            status == TaskStatusType.Done || status == TaskStatusType.Completed;

        public static bool IsTaskCompletedOnTime(TaskEntity task)
        {
            if (!IsTaskCompleted(task.Status)) return false;
            var completedDate = task.CompletedAt ?? task.CreatedAt;
            return completedDate <= task.Deadline;
        }

        public static bool IsTaskCompletedOverdue(TaskEntity task)
        {
            if (!IsTaskCompleted(task.Status)) return false;
            var completedDate = task.CompletedAt ?? task.CreatedAt;
            return completedDate > task.Deadline;
        }

        public static bool IsTaskPendingOverdue(TaskEntity task, DateTime? asOf = null)
        {
            if (IsTaskCompleted(task.Status)) return false;
            return task.Deadline < (asOf ?? DateTime.UtcNow);
        }

        public static string FormatWorkingTime(double hours)
        {
            if (hours <= 0) return "0m";
            int totalMinutes = (int)Math.Round(hours * 60);
            int h = totalMinutes / 60;
            int m = totalMinutes % 60;

            if (h == 0) return $"{m}m";
            if (m == 0) return $"{h}h";
            return $"{h}h {m}m";
        }
    }
}
