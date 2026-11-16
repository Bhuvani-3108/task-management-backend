
using System.Globalization;
using DigiTask.Application.Common.Helpers;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.Repositories
{
    public class TaskRepository : ITaskRepository
    {
        private readonly ApplicationDbContext _context;

        public TaskRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<TaskEntity> CreateAsync(TaskEntity task)
        {
            await _context.Tasks.AddAsync(task);
            await _context.SaveChangesAsync();
            return task;
        }

        public async Task<(IEnumerable<TaskEntity> Items, int TotalCount)> GetAllAsync(
              int page,
              int pageSize,
              string? search,
              TaskStatusType? status,
              PriorityType? priority,
              DepartmentType? department,
              bool assignedToMe,
              int? userId,
              List<int>? assignedToIds)
        {
            var query = _context.Tasks
             .Include(x => x.TaskAssignees)
                 .ThenInclude(x => x.Employee)
             .Include(x => x.AssignedBy)
             .Include(x => x.Attachments)
             .Include(x => x.SubTasks.Where(st => !st.IsDeleted))
                 .ThenInclude(st => st.AssignedTo)
             .Where(x => !x.IsDeleted)
             .AsQueryable();

            if (assignedToMe && userId.HasValue)
            {
                query = query.Where(x =>
                    x.TaskAssignees.Any(a => a.EmployeeId == userId) ||
                    x.SubTasks.Any(st => !st.IsDeleted && st.AssignedToId == userId));
            }

            if (assignedToIds != null && assignedToIds.Any())
            {
                query = query.Where(x =>
                    x.TaskAssignees.Any(a => assignedToIds.Contains(a.EmployeeId)) ||
                    x.SubTasks.Any(st => !st.IsDeleted && assignedToIds.Contains(st.AssignedToId)));
            }

            if (department.HasValue)
            {
                query = query.Where(x => x.Department == department);
            }

            if (status.HasValue)
            {
                query = query.Where(x => x.Status == status);
            }

            if (priority.HasValue)
            {
                query = query.Where(x => x.Priority == priority);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.TaskName.Contains(search) ||
                    x.Description.Contains(search));
            }

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<TaskEntity?> GetByIdAsync(int id)
        {
            return await _context.Tasks
                .Include(x => x.AssignedTo)
                .Include(x => x.AssignedBy)
                .Include(x => x.Attachments)
                .Include(x => x.Activities)
                .Include(x => x.TaskAssignees)
                .ThenInclude(x => x.Employee)
                .Include(t => t.SubTasks.Where(st => !st.IsDeleted))
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        }

        public async Task UpdateAsync(TaskEntity task)
        {
            _context.Tasks.Update(task);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(TaskEntity task)
        {
            task.IsDeleted = true;
            _context.Tasks.Update(task);
            await _context.SaveChangesAsync();
        }


        public async Task<int> GetTotalTasksCountAsync()
        {
            return await _context.Tasks
                .CountAsync(x => !x.IsDeleted);
        }

        public async Task<int> GetCompletedTasksCountAsync()
        {
            return await _context.Tasks
                .CountAsync(x =>
                    x.Status == TaskStatusType.Completed &&
                    !x.IsDeleted);
        }



        public async Task<int> GetHighPriorityOverdueTasksCountAsync()
        {
            return await _context.Tasks
                .CountAsync(x =>
                    x.Priority == PriorityType.High &&
                    x.Deadline < DateTime.UtcNow &&
                    x.Status != TaskStatusType.Completed &&
                    !x.IsDeleted);
        }
        public async Task<int> GetActiveTasksCountAsync()
        {
            return await _context.Tasks
                .CountAsync(x =>
                    x.Status != TaskStatusType.Completed &&
                    !x.IsDeleted);
        }

        public async Task<int> GetOverdueTasksCountAsync()
        {
            return await _context.Tasks
                .CountAsync(x =>
                    x.Deadline < DateTime.UtcNow &&
                    x.Status != TaskStatusType.Completed &&
                    !x.IsDeleted);
        }


        public async Task<TaskStatusOverviewDto> GetTaskStatusOverviewAsync(
            DepartmentType? department)
        {
            var today = DateTime.UtcNow;
            var query = _context.Tasks
            .Where(x => !x.IsDeleted)
            .AsQueryable();

            if (department.HasValue)
            {
                query = query.Where(x => x.Department == department);
            }

            var tasks = await query.ToListAsync();

            var totalTasks = tasks.Count;

            var inProgressTasks = tasks.Count(x =>
                x.Status == TaskStatusType.InProgress);

            var completedTasks = tasks.Count(x =>
                x.Status == TaskStatusType.Completed);

            var pendingTasks = tasks.Count(x =>
                x.Status == TaskStatusType.Pending &&
                x.Deadline >= today);

            var overdueTasks = tasks.Count(x =>
                x.Deadline < today &&
                x.Status != TaskStatusType.Completed);

            return new TaskStatusOverviewDto
            {
                TotalTasks = totalTasks,

                InProgressTasks = inProgressTasks,
                InProgressPercentage = totalTasks == 0
                    ? 0
                    : Math.Round((double)inProgressTasks / totalTasks * 100, 2),

                CompletedTasks = completedTasks,
                CompletedPercentage = totalTasks == 0
                    ? 0
                    : Math.Round((double)completedTasks / totalTasks * 100, 2),

                PendingTasks = pendingTasks,
                PendingPercentage = totalTasks == 0
                    ? 0
                    : Math.Round((double)pendingTasks / totalTasks * 100, 2),

                OverdueTasks = overdueTasks,
                OverduePercentage = totalTasks == 0
                    ? 0
                    : Math.Round((double)overdueTasks / totalTasks * 100, 2)
            };
        }

public async Task<List<RecentTaskDto>> GetRecentTasksAsync(
    
    DepartmentType? department,
    int? assigneeId)        {
            
            var query = _context.Tasks
                .Include(x => x.TaskAssignees)
                    .ThenInclude(x => x.Employee)
                .Include(x => x.AssignedBy)
                .Where(x => !x.IsDeleted)
                .AsQueryable();

            if (department.HasValue)
            {
                query = query.Where(x => x.Department == department);
            }

            if (assigneeId.HasValue)
            {
                query = query.Where(x =>
                    x.TaskAssignees.Any(a => a.EmployeeId == assigneeId.Value));
            }

            return await query
                            .OrderByDescending(x => x.CreatedAt)
              
               .Select(x => new RecentTaskDto
               {
                   TaskId = x.Id,
                   TaskName = x.TaskName,

                   AssignedTo = x.TaskAssignees
                    .Select(a => a.Employee.FirstName + " " + a.Employee.LastName)
                    .ToList(),

                   AssignedById = x.AssignedById,
                   AssignedByRole = x.AssignedByRole,

                   Deadline = x.Deadline,
                   Priority = x.Priority,
                   Status = x.Status,
                   CreatedAt = x.CreatedAt
               })
                .ToListAsync();
        }

        public async Task<List<EmployeePerformanceDto>> GetEmployeePerformanceAsync(
            DepartmentType? department,
            PerformanceFilterType filterType,
            int? month = null,
            int? year = null)
        {
            var today = DateTime.UtcNow;
            int targetYear = (year.HasValue && year.Value > 2000 && year.Value < 2100) ? year.Value : today.Year;

            DateTime fromDate;
            DateTime toDate;

            // Check if an explicit month (1-12) was provided
            if (month.HasValue && month.Value >= 1 && month.Value <= 12)
            {
                fromDate = new DateTime(targetYear, month.Value, 1, 0, 0, 0, DateTimeKind.Utc);
                toDate = fromDate.AddMonths(1);
            }
            // Check if filterType specifies a month (January = 4 to December = 15)
            else if (filterType >= PerformanceFilterType.January && filterType <= PerformanceFilterType.December)
            {
                int monthNumber = (int)filterType - 3; // January = 4 -> 1, December = 15 -> 12
                if (!year.HasValue && monthNumber > today.Month)
                {
                    targetYear = today.Year - 1;
                }
                fromDate = new DateTime(targetYear, monthNumber, 1, 0, 0, 0, DateTimeKind.Utc);
                toDate = fromDate.AddMonths(1);
            }
            else
            {
                switch (filterType)
                {
                    case PerformanceFilterType.Today:
                        fromDate = today.Date;
                        toDate = fromDate.AddDays(1);
                        break;

                    case PerformanceFilterType.Weekly:
                        fromDate = today.AddDays(-7).Date;
                        toDate = today.Date.AddDays(1);
                        break;

                    case PerformanceFilterType.Monthly:
                    default:
                        fromDate = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                        toDate = fromDate.AddMonths(1);
                        break;
                }
            }

            var employeesQuery = _context.Employees
                .Where(x => x.IsActive);    

            if (department.HasValue)
                employeesQuery = employeesQuery.Where(x => x.Department == department);

            var employees = await employeesQuery.ToListAsync();

            var tasks = await _context.Tasks
                .Include(t => t.TaskAssignees)
                .Where(x => !x.IsDeleted && x.CreatedAt >= fromDate && x.CreatedAt < toDate)
                .ToListAsync();

            var result = new List<EmployeePerformanceDto>();

            foreach (var emp in employees)
            {
                var empTasks = tasks
                    .Where(t => (t.TaskAssignees != null && t.TaskAssignees.Any(a => a.EmployeeId == emp.Id)) || t.AssignedToId == emp.Id)
                    .ToList();

                var activeTaskCount = empTasks.Count(t =>
                    t.Status != TaskStatusType.Completed);

                result.Add(new EmployeePerformanceDto
                {
                    EmployeeId = emp.Id,
                    EmployeeName = emp.FirstName + " " + emp.LastName,
                    Department = emp.Department,
                    AssignedTasks = empTasks.Count,

                    CompletedTasks = empTasks.Count(t =>
                        t.Status == TaskStatusType.Completed),

                    OverdueTasks = empTasks.Count(t =>
                        t.Deadline < today &&
                        t.Status != TaskStatusType.Completed),

                    IsAvailable = activeTaskCount == 0
                });
            }

            return result;
        }

        public async Task<TaskReportDto> GetTaskReportAsync(
            DepartmentType? department,
            int? employeeId,
            string? filterType,
            int? month,
            int? year,
            DateTime? startDate,
            DateTime? endDate,
            DateTime now)
        {
            var today = now.Date;
            int targetYear = (year.HasValue && year.Value > 2000 && year.Value < 2100) ? year.Value : today.Year;

            DateTime fromDate;
            DateTime toDate;
            string filterLabel;

            string normalizedFilter = (filterType ?? "last-6-months").Trim().ToLowerInvariant().Replace("_", "-").Replace(" ", "-");

            if (startDate.HasValue && endDate.HasValue)
            {
                fromDate = startDate.Value.Date;
                toDate = endDate.Value.Date.AddDays(1);
                filterLabel = $"{fromDate:dd MMM yyyy} - {endDate.Value:dd MMM yyyy}";
            }
            else if (month.HasValue && month.Value >= 1 && month.Value <= 12)
            {
                fromDate = new DateTime(targetYear, month.Value, 1, 0, 0, 0, DateTimeKind.Utc);
                toDate = fromDate.AddMonths(1);
                filterLabel = $"{fromDate:MMMM yyyy}";
            }
            else
            {
                switch (normalizedFilter)
                {
                    case "today":
                        fromDate = today;
                        toDate = today.AddDays(1);
                        filterLabel = "Today";
                        break;

                    case "weekly":
                    case "last-7-days":
                        fromDate = today.AddDays(-7);
                        toDate = today.AddDays(1);
                        filterLabel = "Last 7 Days";
                        break;

                    case "last-30-days":
                    case "1-month":
                    case "monthly":
                        fromDate = today.AddDays(-30);
                        toDate = today.AddDays(1);
                        filterLabel = "Last 30 Days";
                        break;

                    case "last-3-months":
                    case "3-months":
                        fromDate = today.AddMonths(-3);
                        toDate = today.AddDays(1);
                        filterLabel = "Last 3 Months";
                        break;

                    case "last-4-months":
                    case "4-months":
                        fromDate = today.AddMonths(-4);
                        toDate = today.AddDays(1);
                        filterLabel = "Last 4 Months";
                        break;

                    case "this-year":
                        fromDate = new DateTime(today.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                        toDate = fromDate.AddYears(1);
                        filterLabel = $"Year {today.Year}";
                        break;

                    case "last-year":
                        fromDate = new DateTime(today.Year - 1, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                        toDate = fromDate.AddYears(1);
                        filterLabel = $"Year {today.Year - 1}";
                        break;

                    case "yearly":
                        fromDate = new DateTime(targetYear, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                        toDate = fromDate.AddYears(1);
                        filterLabel = $"Year {targetYear}";
                        break;

                    case "all":
                    case "all-time":
                        fromDate = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                        toDate = DateTime.UtcNow.AddYears(10);
                        filterLabel = "All Time";
                        break;

                    case "last-6-months":
                    case "6-months":
                    default:
                        fromDate = today.AddMonths(-6);
                        toDate = today.AddDays(1);
                        filterLabel = "Last 6 Months";
                        break;
                }
            }

            var employeesQuery = _context.Employees
                .Where(x => x.IsActive);

            if (department.HasValue)
                employeesQuery = employeesQuery.Where(x => x.Department == department.Value);

            if (employeeId.HasValue && employeeId.Value > 0)
                employeesQuery = employeesQuery.Where(x => x.Id == employeeId.Value);

            var employees = await employeesQuery.ToListAsync();

            var tasksQuery = _context.Tasks
                .Include(t => t.TaskAssignees)
                .Include(t => t.Activities)
                .Where(x => !x.IsDeleted);

            if (normalizedFilter != "all" && normalizedFilter != "all-time")
            {
                tasksQuery = tasksQuery.Where(x => x.CreatedAt >= fromDate && x.CreatedAt < toDate);
            }

            if (department.HasValue)
                tasksQuery = tasksQuery.Where(x => x.Department == department.Value);

            var tasks = await tasksQuery
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            var employeeReports = new List<EmployeeReportItemDto>();

            foreach (var emp in employees)
            {
                var empTasks = tasks
                    .Where(t => (t.TaskAssignees != null && t.TaskAssignees.Any(a => a.EmployeeId == emp.Id)) || t.AssignedToId == emp.Id)
                    .ToList();

                var taskDetails = new List<ReportTaskDetailDto>();
                int completedOnTimeCount = 0;
                int completedOverdueCount = 0;
                int inProgressCount = 0;
                int pendingCount = 0;
                int pendingOverdueCount = 0;
                double totalEmpHours = 0;

                foreach (var t in empTasks)
                {
                    bool isCompleted = TaskMetricsHelper.IsTaskCompleted(t.Status);
                    bool isOnTime = isCompleted && TaskMetricsHelper.IsTaskCompletedOnTime(t);
                    bool isOverdue = isCompleted && TaskMetricsHelper.IsTaskCompletedOverdue(t);
                    bool isPendingOverdue = !isCompleted && TaskMetricsHelper.IsTaskPendingOverdue(t, now);
                    bool isInProgress = (t.Status == TaskStatusType.InProgress);
                    bool isPending = !isCompleted && !isInProgress && !isPendingOverdue;

                    double taskHours = TaskMetricsHelper.CalculateTotalWorkingHours(t, now);
                    totalEmpHours += taskHours;

                    if (isOnTime) completedOnTimeCount++;
                    if (isOverdue) completedOverdueCount++;
                    if (isInProgress) inProgressCount++;
                    if (isPending) pendingCount++;
                    if (isPendingOverdue) pendingOverdueCount++;

                    taskDetails.Add(new ReportTaskDetailDto
                    {
                        TaskId = t.Id,
                        TaskName = t.TaskName,
                        Priority = t.Priority,
                        PriorityName = t.Priority.ToString(),
                        Status = t.Status,
                        StatusName = t.Status.ToString(),
                        CreatedAt = t.CreatedAt,
                        Deadline = t.Deadline,
                        CompletedAt = t.CompletedAt,
                        WorkedHours = taskHours,
                        FormattedWorkedTime = TaskMetricsHelper.FormatWorkingTime(taskHours),
                        IsCompleted = isCompleted,
                        IsOnTime = isOnTime,
                        IsOverdue = isOverdue
                    });
                }

                int completedTotal = completedOnTimeCount + completedOverdueCount;
                double onTimeRate = completedTotal > 0
                    ? Math.Round((completedOnTimeCount * 100.0) / completedTotal, 1)
                    : 0;

                double avgHours = empTasks.Count > 0
                    ? Math.Round(totalEmpHours / empTasks.Count, 1)
                    : 0;

                string rating = completedTotal == 0
                    ? "Pending"
                    : (onTimeRate >= 90 ? "Excellent" : onTimeRate >= 70 ? "Good" : "Needs Attention");

                employeeReports.Add(new EmployeeReportItemDto
                {
                    EmployeeId = emp.Id,
                    EmployeeName = $"{emp.FirstName} {emp.LastName}".Trim(),
                    Department = emp.Department,
                    DepartmentName = emp.Department.ToString(),
                    Role = emp.Role,
                    RoleName = emp.Role.ToString(),
                    ProfileImageUrl = emp.ProfileImageUrl,
                    TotalAssigned = empTasks.Count,
                    CompletedCount = completedTotal,
                    CompletedOnTimeCount = completedOnTimeCount,
                    CompletedOverdueCount = completedOverdueCount,
                    InProgressCount = inProgressCount,
                    PendingCount = pendingCount,
                    PendingOverdueCount = pendingOverdueCount,
                    TotalWorkedHours = Math.Round(totalEmpHours, 2),
                    FormattedWorkedTime = TaskMetricsHelper.FormatWorkingTime(totalEmpHours),
                    AverageWorkedHours = avgHours,
                    FormattedAverageTime = TaskMetricsHelper.FormatWorkingTime(avgHours),
                    OnTimeRate = onTimeRate,
                    Rating = rating,
                    Tasks = taskDetails
                });
            }

            // Overall Summary
            int totalTasks = tasks.Count;
            int totalCompleted = tasks.Count(t => TaskMetricsHelper.IsTaskCompleted(t.Status));
            int totalOnTime = tasks.Count(t => TaskMetricsHelper.IsTaskCompleted(t.Status) && TaskMetricsHelper.IsTaskCompletedOnTime(t));
            int totalOverdue = tasks.Count(t => TaskMetricsHelper.IsTaskCompleted(t.Status) && TaskMetricsHelper.IsTaskCompletedOverdue(t));
            int totalInProgress = tasks.Count(t => t.Status == TaskStatusType.InProgress);
            int totalPendingOverdue = tasks.Count(t => !TaskMetricsHelper.IsTaskCompleted(t.Status) && TaskMetricsHelper.IsTaskPendingOverdue(t, now));
            int totalPending = tasks.Count(t => !TaskMetricsHelper.IsTaskCompleted(t.Status) && t.Status != TaskStatusType.InProgress && !TaskMetricsHelper.IsTaskPendingOverdue(t, now));

            double overallHours = tasks.Sum(t => TaskMetricsHelper.CalculateTotalWorkingHours(t, now));
            double overallAvgHours = totalTasks > 0 ? Math.Round(overallHours / totalTasks, 1) : 0;
            double overallOnTimeRate = totalCompleted > 0
                ? Math.Round((totalOnTime * 100.0) / totalCompleted, 1)
                : 0;

            var summary = new ReportPeriodSummaryDto
            {
                TotalTasks = totalTasks,
                TotalCompletedTasks = totalCompleted,
                CompletedOnTimeTasks = totalOnTime,
                CompletedOverdueTasks = totalOverdue,
                InProgressTasks = totalInProgress,
                PendingTasks = totalPending,
                PendingOverdueTasks = totalPendingOverdue,
                OnTimeCompletionRate = overallOnTimeRate,
                TotalWorkedHours = Math.Round(overallHours, 2),
                FormattedTotalWorkedTime = TaskMetricsHelper.FormatWorkingTime(overallHours),
                AverageWorkedHoursPerTask = overallAvgHours,
                FormattedAverageWorkedTime = TaskMetricsHelper.FormatWorkingTime(overallAvgHours),
                FromDate = fromDate,
                ToDate = toDate,
                FilterLabel = filterLabel
            };

            // Monthly Breakdown
            var monthlyBreakdown = tasks
                .GroupBy(t => new { t.CreatedAt.Year, t.CreatedAt.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new MonthlyReportSummaryDto
                {
                    MonthLabel = $"{CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(g.Key.Month)} {g.Key.Year}",
                    Month = g.Key.Month,
                    Year = g.Key.Year,
                    TotalTasks = g.Count(),
                    CompletedOnTime = g.Count(t => TaskMetricsHelper.IsTaskCompleted(t.Status) && TaskMetricsHelper.IsTaskCompletedOnTime(t)),
                    CompletedOverdue = g.Count(t => TaskMetricsHelper.IsTaskCompleted(t.Status) && TaskMetricsHelper.IsTaskCompletedOverdue(t)),
                    InProgress = g.Count(t => t.Status == TaskStatusType.InProgress),
                    TotalWorkedHours = Math.Round(g.Sum(t => TaskMetricsHelper.CalculateTotalWorkingHours(t, now)), 1)
                })
                .ToList();

            return new TaskReportDto
            {
                Summary = summary,
                EmployeeReports = employeeReports,
                MonthlyBreakdown = monthlyBreakdown
            };
        }

        public async Task<TaskEntity?> GetByIdWithAssigneesAsync(int id)
        {
            return await _context.Tasks
                .Include(x => x.TaskAssignees)
                    .ThenInclude(x => x.Employee)

                .Include(x => x.Attachments)

                .Include(x => x.SubTasks.Where(st => !st.IsDeleted))
                    .ThenInclude(st => st.AssignedTo)

                .Include(x => x.Activities)
                    .ThenInclude(a => a.ChangedBy)

                .Include(x => x.Activities)
                    .ThenInclude(a => a.AssignedTo)

                 .Include(x => x.SubTasks.Where(st => !st.IsDeleted))
                    .ThenInclude(st => st.Activities)
                        .ThenInclude(a => a.ChangedBy)

                .Include(x => x.SubTasks.Where(st => !st.IsDeleted))
                    .ThenInclude(st => st.Activities)
                        .ThenInclude(a => a.AssignedTo)

                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

        }

    }
}
