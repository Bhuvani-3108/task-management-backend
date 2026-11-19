using DigiTask.Core.Entities;
using DigiTask.Core.Enum;

namespace DigiTask.Application.Common.Helpers
{
    public static class TaskMetricsHelper
    {
        public static bool IsActiveWorkingStatus(TaskStatusType status) =>
            status == TaskStatusType.InProgress ||
            status == TaskStatusType.Pending ||
            status == TaskStatusType.QcTesting;

        public static void ApplyStatusTransition(TaskEntity task, TaskStatusType newStatus, DateTime now)
        {
            var oldStatus = task.Status;
            if (oldStatus == newStatus) return;

            bool isDone = IsTaskCompleted(newStatus);
            bool wasDone = IsTaskCompleted(oldStatus);

            if (isDone)
            {
                task.CompletedAt = now;
                if (task.StartedAt == null)
                {
                    task.StartedAt = task.CreatedAt;
                }
            }
            else if (wasDone)
            {
                // Re-opened from completed state
                task.CompletedAt = null;
            }

            if (IsActiveWorkingStatus(newStatus) && task.StartedAt == null)
            {
                task.StartedAt = now;
            }

            task.Status = newStatus;
            task.WorkedHours = Math.Round(CalculateWorkingTimeSpan(task, now).TotalHours, 2);
        }

        public static void ApplyStatusTransition(SubTaskEntity subTask, TaskStatusType newStatus, DateTime now)
        {
            var oldStatus = subTask.Status;
            if (oldStatus == newStatus) return;

            bool isDone = IsTaskCompleted(newStatus);
            bool wasDone = IsTaskCompleted(oldStatus);

            if (isDone)
            {
                subTask.CompletedAt = now;
                if (subTask.StartedAt == null)
                {
                    subTask.StartedAt = subTask.CreatedAt;
                }
            }
            else if (wasDone)
            {
                subTask.CompletedAt = null;
            }

            if (IsActiveWorkingStatus(newStatus) && subTask.StartedAt == null)
            {
                subTask.StartedAt = now;
            }

            subTask.Status = newStatus;
            subTask.WorkedHours = Math.Round(CalculateWorkingTimeSpan(subTask, now).TotalHours, 2);
        }

        public static TimeSpan CalculateWorkingTimeSpan(TaskEntity task, DateTime? asOf = null)
        {
            var now = asOf ?? DateTime.UtcNow;

            DateTime? inProgressStartTime = task.StartedAt;

            if (!inProgressStartTime.HasValue && task.Activities != null)
            {
                var inProgressAct = task.Activities
                    .Where(a => a.ActivityType == TaskActivityType.StatusChanged &&
                                (a.NewValue == nameof(TaskStatusType.InProgress) || a.NewValue == "InProgress" || a.NewValue == "In Progress" ||
                                 a.NewValue == nameof(TaskStatusType.Pending) || a.NewValue == "Pending" ||
                                 a.NewValue == nameof(TaskStatusType.QcTesting) || a.NewValue == "QcTesting"))
                    .OrderBy(a => a.CreatedAt)
                    .FirstOrDefault();

                if (inProgressAct != null)
                {
                    inProgressStartTime = inProgressAct.CreatedAt;
                }
            }

            if (!inProgressStartTime.HasValue)
            {
                if (IsActiveWorkingStatus(task.Status) || IsTaskCompleted(task.Status))
                {
                    inProgressStartTime = task.CreatedAt;
                }
                else
                {
                    // Task has not entered an active working status yet
                    return TimeSpan.Zero;
                }
            }

            var startTime = inProgressStartTime.Value;

            bool isCompleted = IsTaskCompleted(task.Status);
            DateTime endTime = isCompleted
                ? (task.CompletedAt ?? now)
                : now;

            if (isCompleted && !task.CompletedAt.HasValue && task.Activities != null)
            {
                var completedAct = task.Activities
                    .Where(a => a.ActivityType == TaskActivityType.StatusChanged &&
                                (a.NewValue == nameof(TaskStatusType.Completed) || a.NewValue == nameof(TaskStatusType.Done)))
                    .OrderByDescending(a => a.CreatedAt)
                    .FirstOrDefault();

                if (completedAct != null)
                {
                    endTime = completedAct.CreatedAt;
                }
            }

            if (endTime < startTime)
            {
                return TimeSpan.Zero;
            }

            TimeSpan activeTime = TimeSpan.Zero;

            if (task.Activities != null && task.Activities.Count > 0)
            {
                var statusChanges = task.Activities
                    .Where(a => a.ActivityType == TaskActivityType.StatusChanged && a.CreatedAt >= startTime.AddSeconds(-5))
                    .OrderBy(a => a.CreatedAt)
                    .ToList();

                if (statusChanges.Count > 0)
                {
                    var currentTime = startTime;

                    TaskStatusType currentStatus = TaskStatusType.InProgress;
                    if (Enum.TryParse<TaskStatusType>(statusChanges[0].OldValue, true, out var initialParsed))
                    {
                        currentStatus = initialParsed;
                    }

                    foreach (var act in statusChanges)
                    {
                        var changeTime = act.CreatedAt;
                        if (changeTime > endTime)
                        {
                            changeTime = endTime;
                        }

                        if (changeTime > currentTime)
                        {
                            if (IsActiveWorkingStatus(currentStatus))
                            {
                                activeTime += (changeTime - currentTime);
                            }
                        }

                        currentTime = changeTime;

                        if (Enum.TryParse<TaskStatusType>(act.NewValue, true, out var newStatus))
                        {
                            currentStatus = newStatus;
                        }

                        if (currentTime >= endTime)
                        {
                            break;
                        }
                    }

                    if (currentTime < endTime)
                    {
                        if (IsActiveWorkingStatus(currentStatus))
                        {
                            activeTime += (endTime - currentTime);
                        }
                    }
                }
            }

            if (activeTime <= TimeSpan.Zero)
            {
                if (task.Status == TaskStatusType.OnHold || task.Status == TaskStatusType.ToDo)
                {
                    return TimeSpan.Zero;
                }

                activeTime = (endTime - startTime);
            }

            // Include subtasks if present
            if (task.SubTasks != null && task.SubTasks.Any(st => !st.IsDeleted))
            {
                var subSpan = TimeSpan.Zero;
                foreach (var st in task.SubTasks.Where(st => !st.IsDeleted))
                {
                    subSpan += CalculateWorkingTimeSpan(st, asOf);
                }
                if (subSpan > TimeSpan.Zero)
                {
                    activeTime = activeTime > TimeSpan.Zero ? (activeTime + subSpan) : subSpan;
                }
            }

            return activeTime;
        }

        public static TimeSpan CalculateWorkingTimeSpan(SubTaskEntity subTask, DateTime? asOf = null)
        {
            var now = asOf ?? DateTime.UtcNow;

            DateTime? inProgressStartTime = subTask.StartedAt;

            if (!inProgressStartTime.HasValue && subTask.Activities != null)
            {
                var inProgressAct = subTask.Activities
                    .Where(a => a.ActivityType == SubTaskActivityType.StatusChanged &&
                                (a.NewValue == nameof(TaskStatusType.InProgress) || a.NewValue == "InProgress" || a.NewValue == "In Progress" ||
                                 a.NewValue == nameof(TaskStatusType.Pending) || a.NewValue == "Pending" ||
                                 a.NewValue == nameof(TaskStatusType.QcTesting) || a.NewValue == "QcTesting"))
                    .OrderBy(a => a.CreatedAt)
                    .FirstOrDefault();

                if (inProgressAct != null)
                {
                    inProgressStartTime = inProgressAct.CreatedAt;
                }
            }

            if (!inProgressStartTime.HasValue)
            {
                if (IsActiveWorkingStatus(subTask.Status) || IsTaskCompleted(subTask.Status))
                {
                    inProgressStartTime = subTask.CreatedAt;
                }
                else
                {
                    return TimeSpan.Zero;
                }
            }

            var startTime = inProgressStartTime.Value;

            bool isCompleted = IsTaskCompleted(subTask.Status);
            DateTime endTime = isCompleted
                ? (subTask.CompletedAt ?? now)
                : now;

            if (isCompleted && !subTask.CompletedAt.HasValue && subTask.Activities != null)
            {
                var completedAct = subTask.Activities
                    .Where(a => a.ActivityType == SubTaskActivityType.StatusChanged &&
                                (a.NewValue == nameof(TaskStatusType.Completed) || a.NewValue == nameof(TaskStatusType.Done)))
                    .OrderByDescending(a => a.CreatedAt)
                    .FirstOrDefault();

                if (completedAct != null)
                {
                    endTime = completedAct.CreatedAt;
                }
            }

            if (endTime < startTime)
            {
                return TimeSpan.Zero;
            }

            TimeSpan activeTime = TimeSpan.Zero;

            if (subTask.Activities != null && subTask.Activities.Count > 0)
            {
                var statusChanges = subTask.Activities
                    .Where(a => a.ActivityType == SubTaskActivityType.StatusChanged && a.CreatedAt >= startTime.AddSeconds(-5))
                    .OrderBy(a => a.CreatedAt)
                    .ToList();

                if (statusChanges.Count > 0)
                {
                    var currentTime = startTime;

                    TaskStatusType currentStatus = TaskStatusType.InProgress;
                    if (Enum.TryParse<TaskStatusType>(statusChanges[0].OldValue, true, out var initialParsed))
                    {
                        currentStatus = initialParsed;
                    }

                    foreach (var act in statusChanges)
                    {
                        var changeTime = act.CreatedAt;
                        if (changeTime > endTime)
                        {
                            changeTime = endTime;
                        }

                        if (changeTime > currentTime)
                        {
                            if (IsActiveWorkingStatus(currentStatus))
                            {
                                activeTime += (changeTime - currentTime);
                            }
                        }

                        currentTime = changeTime;

                        if (Enum.TryParse<TaskStatusType>(act.NewValue, true, out var newStatus))
                        {
                            currentStatus = newStatus;
                        }

                        if (currentTime >= endTime)
                        {
                            break;
                        }
                    }

                    if (currentTime < endTime)
                    {
                        if (IsActiveWorkingStatus(currentStatus))
                        {
                            activeTime += (endTime - currentTime);
                        }
                    }
                }
            }

            if (activeTime <= TimeSpan.Zero)
            {
                if (subTask.Status == TaskStatusType.OnHold || subTask.Status == TaskStatusType.ToDo)
                {
                    return TimeSpan.Zero;
                }

                activeTime = (endTime - startTime);
            }

            return activeTime;
        }

        public static string FormatWorkingHours(TimeSpan timeSpan)
        {
            if (timeSpan <= TimeSpan.Zero)
            {
                return "0 mins";
            }

            int totalSeconds = (int)Math.Round(timeSpan.TotalSeconds);
            if (totalSeconds <= 0)
            {
                return "0 mins";
            }

            if (totalSeconds < 60)
            {
                return $"{totalSeconds} secs";
            }

            int totalMinutes = (int)Math.Round(timeSpan.TotalMinutes);
            if (totalMinutes <= 0)
            {
                return $"{totalSeconds} secs";
            }

            int days = totalMinutes / (24 * 60);
            int remainingMinutes = totalMinutes % (24 * 60);
            int hours = remainingMinutes / 60;
            int minutes = remainingMinutes % 60;

            var parts = new List<string>();

            if (days > 0)
            {
                parts.Add(days == 1 ? "1 day" : $"{days} days");
            }

            if (hours > 0)
            {
                parts.Add(hours == 1 ? "1 hr" : $"{hours} hrs");
            }

            if (minutes > 0)
            {
                parts.Add(minutes == 1 ? "1 min" : $"{minutes} mins");
            }

            if (parts.Count == 0)
            {
                return "1 min";
            }

            return string.Join(" ", parts);
        }

        public static string GetWorkingHours(TaskEntity task, DateTime? asOf = null)
        {
            var span = CalculateWorkingTimeSpan(task, asOf);
            return FormatWorkingHours(span);
        }

        public static string GetWorkingHours(SubTaskEntity subTask, DateTime? asOf = null)
        {
            var span = CalculateWorkingTimeSpan(subTask, asOf);
            return FormatWorkingHours(span);
        }

        public static double CalculateTotalWorkingHours(TaskEntity task, DateTime? asOf = null)
        {
            var span = CalculateWorkingTimeSpan(task, asOf);
            return Math.Round(span.TotalHours, 2);
        }

        public static double CalculateTotalWorkingHours(SubTaskEntity subTask, DateTime? asOf = null)
        {
            var span = CalculateWorkingTimeSpan(subTask, asOf);
            return Math.Round(span.TotalHours, 2);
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

        public static string FormatDesignation(DesignationType designation) => designation switch
        {
            DesignationType.SeniorSoftwareDeveloper => "Senior Software Developer",
            DesignationType.JuniorSoftwareDeveloper => "Software Developer",
            DesignationType.Tester => "QA Tester",
            DesignationType.UIUXDesigner => "UI/UX Designer",
            DesignationType.GraphicDesigner => "Graphic Designer",
            DesignationType.VideoEditor => "Video Editor",
            DesignationType.SocialMediaManager => "Social Media Manager",
            DesignationType.Executive => "Executive",
            DesignationType.BusinessDevelopmentManager => "Business Development Manager",
            DesignationType.BusinessExecutive => "Business Executive",
            DesignationType.Telecaller => "Telecaller",
            DesignationType.Accountant => "Accountant",
            _ => designation.ToString()
        };

        public static string FormatDepartment(DepartmentType department) => department switch
        {
            DepartmentType.SoftwareDevelopment => "Development",
            DepartmentType.CreativeTeam => "Creative Team",
            DepartmentType.DigitalMarketing => "Digital Marketing",
            DepartmentType.SalesAndMarketing => "Sales & Marketing",
            DepartmentType.Accounts => "Accounts",
            _ => department.ToString()
        };
    }
}
