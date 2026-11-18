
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
              List<int>? assignedToIds,
              DateTime? fromDate = null,
              DateTime? toDate = null)
        {
            var query = _context.Tasks
             .Include(x => x.TaskAssignees)
                 .ThenInclude(x => x.Employee)
             .Include(x => x.AssignedBy)
             .Include(x => x.Attachments)
             .Include(x => x.SubTasks.Where(st => !st.IsDeleted))
                 .ThenInclude(st => st.AssignedTo)
             .Include(x => x.SubTasks.Where(st => !st.IsDeleted))
                 .ThenInclude(st => st.Activities)
             .Include(x => x.Activities)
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

            // ─── Date Picker Filter (fromDate to toDate) ───
            if (fromDate.HasValue)
            {
                var fDate = fromDate.Value.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc)
                    : fromDate.Value.ToUniversalTime().Date;

                query = query.Where(x => x.CreatedAt >= fDate);
            }

            if (toDate.HasValue)
            {
                var val = toDate.Value.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(toDate.Value, DateTimeKind.Utc)
                    : toDate.Value.ToUniversalTime();

                // If user selected date with 00:00:00 time, include the full day
                var tDate = (val.TimeOfDay == TimeSpan.Zero) ? val.Date.AddDays(1) : val;

                query = query.Where(x => x.CreatedAt < tDate);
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
                    .ThenInclude(st => st.AssignedTo)
                .Include(t => t.SubTasks.Where(st => !st.IsDeleted))
                    .ThenInclude(st => st.Activities)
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
            int? assigneeId)
        {
            var query = _context.Tasks
                .Include(x => x.TaskAssignees)
                    .ThenInclude(x => x.Employee)
                .Include(x => x.AssignedBy)
                .Include(x => x.Activities)
                .Where(x => !x.IsDeleted)
                .AsQueryable();

            if (department.HasValue)
            {
                query = query.Where(x => x.Department == department);
            }

            if (assigneeId.HasValue)
            {
                query = query.Where(x =>
                    x.TaskAssignees.Any(a => a.EmployeeId == assigneeId.Value) ||
                    x.AssignedToId == assigneeId.Value ||
                    x.SubTasks.Any(st => !st.IsDeleted && st.AssignedToId == assigneeId.Value));
            }

            var tasks = await query
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            return tasks.Select(x => new RecentTaskDto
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
                CreatedAt = x.CreatedAt,
                WorkingHours = TaskMetricsHelper.GetWorkingHours(x),
                WorkedTime = TaskMetricsHelper.GetWorkingHours(x)
            }).ToList();
        }

        public async Task<List<EmployeePerformanceDto>> GetEmployeePerformanceAsync(
            DepartmentType? department,
            int? targetEmployeeId,
            PerformanceFilterType filterType,
            int? month = null,
            int? year = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            string? period = null)
        {
            var today = DateTime.UtcNow;
            int targetYear = (year.HasValue && year.Value > 2000 && year.Value < 2100) ? year.Value : today.Year;

            DateTime fromDate;
            DateTime toDate;

            string normalizedPeriod = (period ?? string.Empty).Trim().ToLowerInvariant().Replace("-", "_").Replace(" ", "_");

            // 1. Custom Range: StartDate & EndDate
            if (startDate.HasValue && endDate.HasValue)
            {
                fromDate = DateTime.SpecifyKind(startDate.Value.Date, DateTimeKind.Utc);
                toDate = DateTime.SpecifyKind(endDate.Value.Date.AddDays(1), DateTimeKind.Utc);
            }
            // 2. Last 6 Months
            else if (normalizedPeriod == "last_6_months" || normalizedPeriod == "6_months" || normalizedPeriod == "last6months")
            {
                var startMonth = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-5);
                fromDate = startMonth;
                toDate = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);
            }
            // 3. Month Wise
            else if (month.HasValue && month.Value >= 1 && month.Value <= 12)
            {
                fromDate = new DateTime(targetYear, month.Value, 1, 0, 0, 0, DateTimeKind.Utc);
                toDate = fromDate.AddMonths(1);
            }
            else if (filterType >= PerformanceFilterType.January && filterType <= PerformanceFilterType.December)
            {
                int monthNumber = (int)filterType - 3;
                if (!year.HasValue && monthNumber > today.Month)
                {
                    targetYear = today.Year - 1;
                }
                fromDate = new DateTime(targetYear, monthNumber, 1, 0, 0, 0, DateTimeKind.Utc);
                toDate = fromDate.AddMonths(1);
            }
            else if (normalizedPeriod == "prev_month" || normalizedPeriod == "previous_month")
            {
                var prevMonthDate = today.AddMonths(-1);
                fromDate = new DateTime(prevMonthDate.Year, prevMonthDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                toDate = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            }
            // 4. Year Wise
            else if (normalizedPeriod == "last_year")
            {
                fromDate = new DateTime(today.Year - 1, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                toDate = new DateTime(today.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            }
            else if (normalizedPeriod == "year_wise" || normalizedPeriod == "yearly" || normalizedPeriod == "this_year" || (year.HasValue && !month.HasValue))
            {
                fromDate = new DateTime(targetYear, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                toDate = fromDate.AddYears(1);
            }
            // 5. Presets
            else if (normalizedPeriod == "this_week" || filterType == PerformanceFilterType.Weekly)
            {
                fromDate = today.AddDays(-7).Date;
                toDate = today.Date.AddDays(1);
            }
            else if (normalizedPeriod == "today" || filterType == PerformanceFilterType.Today)
            {
                fromDate = today.Date;
                toDate = fromDate.AddDays(1);
            }
            else if (normalizedPeriod == "all" || normalizedPeriod == "all_time")
            {
                fromDate = DateTime.MinValue;
                toDate = DateTime.MaxValue;
            }
            else // Default: this_month / Monthly
            {
                fromDate = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                toDate = fromDate.AddMonths(1);
            }

            var employeesQuery = _context.Employees
                .Where(x => x.IsActive);

            // Role-based scoping: single employee vs department vs all
            if (targetEmployeeId.HasValue && targetEmployeeId.Value > 0)
            {
                employeesQuery = employeesQuery.Where(x => x.Id == targetEmployeeId.Value);
            }
            else if (department.HasValue)
            {
                employeesQuery = employeesQuery.Where(x => x.Department == department.Value);
            }

            var employees = await employeesQuery.ToListAsync();

            var allTasks = await _context.Tasks
                .Include(t => t.TaskAssignees)
                .Where(x => !x.IsDeleted)
                .ToListAsync();

            var periodTasks = allTasks
                .Where(x => x.CreatedAt >= fromDate && x.CreatedAt < toDate)
                .ToList();

            var avatarColors = new[]
            {
                "#b91c1c", // red
                "#1e3a8a", // navy
                "#047857", // emerald
                "#b45309", // amber
                "#6d28d9", // purple
                "#0e7490", // cyan
                "#be185d", // pink
            };

            var result = new List<EmployeePerformanceDto>();

            // Determine timeline anchor month
            DateTime timelineAnchor;
            if (month.HasValue && month.Value >= 1 && month.Value <= 12)
            {
                timelineAnchor = new DateTime(targetYear, month.Value, 1, 0, 0, 0, DateTimeKind.Utc);
            }
            else if (year.HasValue && year.Value != today.Year)
            {
                timelineAnchor = new DateTime(targetYear, 12, 1, 0, 0, 0, DateTimeKind.Utc);
            }
            else
            {
                timelineAnchor = today;
            }

            foreach (var emp in employees)
            {
                var empAllTasks = allTasks
                    .Where(t => (t.TaskAssignees != null && t.TaskAssignees.Any(a => a.EmployeeId == emp.Id)) || t.AssignedToId == emp.Id)
                    .ToList();

                var empPeriodTasks = periodTasks
                    .Where(t => (t.TaskAssignees != null && t.TaskAssignees.Any(a => a.EmployeeId == emp.Id)) || t.AssignedToId == emp.Id)
                    .ToList();

                int assignedCount = empPeriodTasks.Count;
                int completedCount = empPeriodTasks.Count(t =>
                    t.Status == TaskStatusType.Completed || t.Status == TaskStatusType.Done);

                int doneOnTimeCount = empPeriodTasks.Count(t =>
                    (t.Status == TaskStatusType.Completed || t.Status == TaskStatusType.Done) &&
                    (t.Deadline == default || (t.CompletedAt ?? t.CreatedAt) <= t.Deadline));

                int overdueCount = empPeriodTasks.Count(t =>
                    t.Deadline != default &&
                    t.Deadline < today &&
                    t.Status != TaskStatusType.Completed &&
                    t.Status != TaskStatusType.Done);

                int activeTasksCount = empAllTasks.Count(t =>
                    t.Status != TaskStatusType.Completed && t.Status != TaskStatusType.Done);

                bool isAvailable = activeTasksCount == 0;
                int unassignedTasks = isAvailable ? 1 : 0;

                // Rates & points calculation matching frontend
                double compRate = assignedCount > 0 ? ((double)completedCount / assignedCount) * 100.0 : 0.0;
                double onTimeRate = completedCount > 0 ? ((double)doneOnTimeCount / completedCount) * 100.0 : (assignedCount == 0 ? 100.0 : 0.0);
                double overdueRatio = assignedCount > 0 ? ((double)overdueCount / assignedCount) * 100.0 : 0.0;
                double lowOverdueRate = Math.Max(0.0, 100.0 - overdueRatio);

                int calculatedScore = Math.Min(100, Math.Max(0, (int)Math.Round(compRate * 0.5 + onTimeRate * 0.3 + lowOverdueRate * 0.2)));
                int completionRate = (int)Math.Round(compRate);

                // 6-Month Timeline
                var timeline = new List<MonthlyTimelineItemDto>();
                for (int i = 5; i >= 0; i--)
                {
                    var mDate = timelineAnchor.AddMonths(-i);
                    var mKey = mDate.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                    var mLabel = mDate.ToString("MMM", CultureInfo.InvariantCulture);

                    var mTasks = empAllTasks
                        .Where(t => t.CreatedAt.Year == mDate.Year && t.CreatedAt.Month == mDate.Month)
                        .ToList();

                    int mAssigned = mTasks.Count;
                    int mCompleted = mTasks.Count(t =>
                        t.Status == TaskStatusType.Completed || t.Status == TaskStatusType.Done);

                    int mOverdue = mTasks.Count(t =>
                        t.Deadline != default &&
                        t.Deadline < today &&
                        t.Status != TaskStatusType.Completed &&
                        t.Status != TaskStatusType.Done);

                    double mCompRate = mAssigned > 0 ? ((double)mCompleted / mAssigned) * 100.0 : 0.0;
                    double mOverdueRatio = mAssigned > 0 ? ((double)mOverdue / mAssigned) * 100.0 : 0.0;
                    int mScore = mAssigned > 0
                        ? Math.Min(100, Math.Max(0, (int)Math.Round(mCompRate * 0.7 + Math.Max(0.0, 100.0 - mOverdueRatio) * 0.3)))
                        : 0;

                    timeline.Add(new MonthlyTimelineItemDto
                    {
                        Month = mLabel,
                        Key = mKey,
                        Assigned = mAssigned,
                        Completed = mCompleted,
                        Overdue = mOverdue,
                        Score = mScore
                    });
                }

                // Delta comparison
                int currentScore = timeline.Count > 0 ? timeline[^1].Score : calculatedScore;
                int prevScore = timeline.Count > 1 ? timeline[^2].Score : currentScore;
                int delta = currentScore - prevScore;
                string scoreDelta = delta >= 0 ? $"+{delta}.0 vs previous" : $"{delta}.0 vs previous";
                string deltaType = delta >= 0 ? "up" : "down";

                // Avatar color
                int colorIndex = Math.Abs(emp.Id) % avatarColors.Length;
                string avatarColor = avatarColors[colorIndex];

                // Department Name
                string deptName = emp.Department switch
                {
                    DepartmentType.SoftwareDevelopment => "Software Development",
                    DepartmentType.CreativeTeam => "Creative Team",
                    DepartmentType.DigitalMarketing => "Digital Marketing",
                    DepartmentType.SalesAndMarketing => "Sales & Marketing",
                    DepartmentType.Accounts => "Accounts",
                    _ => emp.Department.ToString()
                };

                string designationName = TaskMetricsHelper.FormatDesignation(emp.Designation);

                result.Add(new EmployeePerformanceDto
                {
                    EmployeeId = emp.Id,
                    EmployeeName = $"{emp.FirstName} {emp.LastName}".Trim(),
                    Email = emp.Email,
                    Department = emp.Department,
                    DepartmentName = deptName,
                    Designation = designationName,
                    ProfilePictureUrl = emp.ProfileImageUrl,
                    AvatarColor = avatarColor,
                    AssignedTasks = assignedCount,
                    CompletedTasks = completedCount,
                    DoneOnTime = doneOnTimeCount,
                    OverdueTasks = overdueCount,
                    UnassignedTasks = unassignedTasks,
                    CompletionRate = completionRate,
                    CalculatedScore = calculatedScore,
                    IsAvailable = isAvailable,
                    ScoreDelta = scoreDelta,
                    DeltaType = deltaType,
                    MonthlyTimeline = timeline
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
                    case "this-week":
                    case "last-7-days":
                        fromDate = today.AddDays(-7);
                        toDate = today.AddDays(1);
                        filterLabel = "Last 7 Days";
                        break;

                    case "this-month":
                        fromDate = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                        toDate = fromDate.AddMonths(1);
                        filterLabel = $"{fromDate:MMMM yyyy}";
                        break;

                    case "prev-month":
                    case "previous-month":
                        var prevMonthDate = today.AddMonths(-1);
                        fromDate = new DateTime(prevMonthDate.Year, prevMonthDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                        toDate = fromDate.AddMonths(1);
                        filterLabel = $"{fromDate:MMMM yyyy}";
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

            // Determine whether this is single-month (4 weekly slices) or multi-month (monthly slices, e.g. 6 months)
            bool isSingleMonth = false;
            if (month.HasValue && month.Value >= 1 && month.Value <= 12)
            {
                isSingleMonth = true;
            }
            else if (normalizedFilter == "today" || normalizedFilter == "weekly" || normalizedFilter == "last-7-days" ||
                     normalizedFilter == "monthly" || normalizedFilter == "1-month" || normalizedFilter == "this-month" ||
                     normalizedFilter == "prev-month" || normalizedFilter == "previous-month" || normalizedFilter == "last-30-days")
            {
                isSingleMonth = true;
            }
            else if (startDate.HasValue && endDate.HasValue && (endDate.Value - startDate.Value).TotalDays <= 35)
            {
                isSingleMonth = true;
            }

            string periodAtAGlanceTitle = isSingleMonth ? "THE MONTH AT A GLANCE" : "THE PERIOD AT A GLANCE";
            string trendSectionTitle = isSingleMonth ? "WEEKLY DELIVERY TREND" : "MONTHLY DELIVERY TREND";
            string trendSectionSubtitle = isSingleMonth ? "Tasks completed each week" : "Tasks completed each month";
            string trendColumnHeader = isSingleMonth ? "WEEK" : "MONTH";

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
                int doneOnTime = completedOnTimeCount;
                int overdueTotal = completedOverdueCount + pendingOverdueCount;

                // Rates & Points matching Frontend EmployeeDetailPanel.jsx
                double compRateNum = empTasks.Count > 0 ? ((double)completedTotal / empTasks.Count) * 100.0 : 0.0;
                double compRate = Math.Round(compRateNum, 1);
                double compPts = Math.Round(compRateNum * 0.5, 1);

                double onTimeRateNum = completedTotal > 0 ? ((double)doneOnTime / completedTotal) * 100.0 : (empTasks.Count == 0 ? 100.0 : 0.0);
                double onTimeRate = Math.Round(onTimeRateNum, 1);
                double onTimePts = Math.Round(onTimeRateNum * 0.3, 1);

                double overdueRatio = empTasks.Count > 0 ? ((double)overdueTotal / empTasks.Count) * 100.0 : 0.0;
                double lowOverdueRateNum = Math.Max(0.0, 100.0 - overdueRatio);
                double lowOverdueRate = Math.Round(lowOverdueRateNum, 1);
                double lowOverduePts = Math.Round(lowOverdueRateNum * 0.2, 1);

                int calcScore = Math.Clamp((int)Math.Round(compPts + onTimePts + lowOverduePts), 0, 100);

                string rating = calcScore >= 85 ? "Excellent"
                    : calcScore >= 70 ? "Good"
                    : calcScore >= 50 ? "Needs Improvement"
                    : "At Risk";

                double avgHours = empTasks.Count > 0
                    ? Math.Round(totalEmpHours / empTasks.Count, 1)
                    : 0;

                var activeDates = empTasks
                    .Where(t => t.CompletedAt.HasValue)
                    .Select(t => t.CompletedAt!.Value.Date)
                    .Concat(empTasks.Select(t => t.CreatedAt.Date))
                    .Distinct()
                    .Count();
                int activeDays = Math.Max(1, activeDates);
                double avgPerActiveDay = totalEmpHours / activeDays;

                int tasksWithLogs = taskDetails.Count(t => t.WorkedHours > 0);
                double estimatedHours = Math.Round(Math.Max(totalEmpHours > 0 ? totalEmpHours * 1.12 : 160, empTasks.Count * 3.33), 1);
                double timeUsedVsEstimate = estimatedHours > 0 ? Math.Round((totalEmpHours / estimatedHours) * 100.0, 1) : 0;

                // Build trends: 4 weeks for single month, or trailing months for multi-month / last 6 months
                var weeklyTrends = new List<WeeklyDeliveryTrendDto>();

                if (isSingleMonth)
                {
                    var totalPeriodDays = Math.Max(1, (toDate - fromDate).TotalDays);
                    var weekSliceDays = totalPeriodDays / 4.0;

                    for (int w = 1; w <= 4; w++)
                    {
                        var wStart = fromDate.AddDays((w - 1) * weekSliceDays);
                        var wEnd = (w == 4) ? toDate : fromDate.AddDays(w * weekSliceDays);

                        var wAssigned = empTasks.Count(t => t.CreatedAt >= wStart && t.CreatedAt < wEnd);
                        var wCompleted = empTasks.Count(t => t.CompletedAt.HasValue && t.CompletedAt.Value >= wStart && t.CompletedAt.Value < wEnd);
                        var wOverdue = empTasks.Count(t => 
                            (t.CompletedAt.HasValue && t.CompletedAt.Value >= wStart && t.CompletedAt.Value < wEnd && TaskMetricsHelper.IsTaskCompletedOverdue(t)) ||
                            (!t.CompletedAt.HasValue && t.CreatedAt >= wStart && t.CreatedAt < wEnd && TaskMetricsHelper.IsTaskPendingOverdue(t, now)));

                        var wHours = empTasks
                            .Where(t => (t.CompletedAt.HasValue && t.CompletedAt.Value >= wStart && t.CompletedAt.Value < wEnd) ||
                                        (t.CreatedAt >= wStart && t.CreatedAt < wEnd))
                            .Sum(t => TaskMetricsHelper.CalculateTotalWorkingHours(t, now));

                        int wScore = wAssigned > 0
                            ? Math.Clamp((int)Math.Round(((double)wCompleted / wAssigned) * 70.0 + (100.0 - ((double)wOverdue / wAssigned) * 100.0) * 0.3), 0, 100)
                            : 0;

                        weeklyTrends.Add(new WeeklyDeliveryTrendDto
                        {
                            WeekLabel = $"Week {w}",
                            AssignedCount = wAssigned,
                            CompletedCount = wCompleted,
                            OverdueCount = wOverdue,
                            Score = wScore,
                            TrackedHours = Math.Round(wHours, 2),
                            FormattedTrackedTime = TaskMetricsHelper.FormatWorkingTime(wHours)
                        });
                    }
                }
                else
                {
                    int sliceCount = 6;
                    if (normalizedFilter == "last-3-months" || normalizedFilter == "3-months") sliceCount = 3;
                    else if (normalizedFilter == "last-4-months" || normalizedFilter == "4-months") sliceCount = 4;
                    else sliceCount = 6;

                    var endAnchor = toDate.AddDays(-1);
                    for (int m = sliceCount - 1; m >= 0; m--)
                    {
                        var mDate = endAnchor.AddMonths(-m);
                        var mStart = new DateTime(mDate.Year, mDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                        var mEnd = mStart.AddMonths(1);

                        var mAssigned = empTasks.Count(t => t.CreatedAt >= mStart && t.CreatedAt < mEnd);
                        var mCompleted = empTasks.Count(t => t.CompletedAt.HasValue && t.CompletedAt.Value >= mStart && t.CompletedAt.Value < mEnd);
                        var mOverdue = empTasks.Count(t => 
                            (t.CompletedAt.HasValue && t.CompletedAt.Value >= mStart && t.CompletedAt.Value < mEnd && TaskMetricsHelper.IsTaskCompletedOverdue(t)) ||
                            (!t.CompletedAt.HasValue && t.CreatedAt >= mStart && t.CreatedAt < mEnd && TaskMetricsHelper.IsTaskPendingOverdue(t, now)));

                        var mHours = empTasks
                            .Where(t => (t.CompletedAt.HasValue && t.CompletedAt.Value >= mStart && t.CompletedAt.Value < mEnd) ||
                                        (t.CreatedAt >= mStart && t.CreatedAt < mEnd))
                            .Sum(t => TaskMetricsHelper.CalculateTotalWorkingHours(t, now));

                        int mScore = mAssigned > 0
                            ? Math.Clamp((int)Math.Round(((double)mCompleted / mAssigned) * 70.0 + (100.0 - ((double)mOverdue / mAssigned) * 100.0) * 0.3), 0, 100)
                            : 0;

                        weeklyTrends.Add(new WeeklyDeliveryTrendDto
                        {
                            WeekLabel = mDate.ToString("MMM", CultureInfo.InvariantCulture),
                            AssignedCount = mAssigned,
                            CompletedCount = mCompleted,
                            OverdueCount = mOverdue,
                            Score = mScore,
                            TrackedHours = Math.Round(mHours, 2),
                            FormattedTrackedTime = TaskMetricsHelper.FormatWorkingTime(mHours)
                        });
                    }
                }

                employeeReports.Add(new EmployeeReportItemDto
                {
                    EmployeeId = emp.Id,
                    EmployeeCode = $"EMP{emp.Id:D3}",
                    EmployeeName = $"{emp.FirstName} {emp.LastName}".Trim(),
                    Email = emp.Email ?? string.Empty,
                    Department = emp.Department,
                    DepartmentName = TaskMetricsHelper.FormatDepartment(emp.Department),
                    Designation = emp.Designation,
                    DesignationName = TaskMetricsHelper.FormatDesignation(emp.Designation),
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
                    DoneOnTimeCount = doneOnTime,
                    OverdueCount = overdueTotal,
                    CalculatedScore = calcScore,
                    ScoreDelta = "+0.0 vs previous",
                    DeltaType = "up",
                    LowOverdueRate = lowOverdueRate,
                    CompletionPoints = compPts,
                    OnTimePoints = onTimePts,
                    LowOverduePoints = lowOverduePts,
                    TotalWorkedHours = Math.Round(totalEmpHours, 2),
                    FormattedWorkedTime = TaskMetricsHelper.FormatWorkingTime(totalEmpHours),
                    AverageWorkedHours = avgHours,
                    FormattedAverageTime = TaskMetricsHelper.FormatWorkingTime(avgHours),
                    ActiveDaysCount = activeDays,
                    FormattedAverageActiveDayTime = TaskMetricsHelper.FormatWorkingTime(avgPerActiveDay),
                    TasksWithTimeLogsCount = tasksWithLogs,
                    EstimatedHours = estimatedHours,
                    FormattedEstimatedTime = TaskMetricsHelper.FormatWorkingTime(estimatedHours),
                    TimeUsedVsEstimatePercent = timeUsedVsEstimate,
                    OnTimeRate = onTimeRate,
                    CompletionRate = compRate,
                    Rating = rating,
                    IsMonthlyTrend = !isSingleMonth,
                    TrendSectionTitle = trendSectionTitle,
                    TrendSectionSubtitle = trendSectionSubtitle,
                    TrendColumnHeader = trendColumnHeader,
                    PeriodAtAGlanceTitle = periodAtAGlanceTitle,
                    WeeklyTrends = weeklyTrends,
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
                FilterLabel = filterLabel,
                IsMonthlyTrend = !isSingleMonth,
                TrendSectionTitle = trendSectionTitle,
                TrendSectionSubtitle = trendSectionSubtitle,
                TrendColumnHeader = trendColumnHeader,
                PeriodAtAGlanceTitle = periodAtAGlanceTitle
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
