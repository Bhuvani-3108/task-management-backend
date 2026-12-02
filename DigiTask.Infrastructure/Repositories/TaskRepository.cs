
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
              int? department,
              bool assignedToMe,
              int? userId,
              List<int>? assignedToIds,
              DateTime? fromDate = null,
              DateTime? toDate = null)
        {
            var query = _context.Tasks
             .Include(x => x.TaskAssignees)
                 .ThenInclude(x => x.Employee)
             .Include(x => x.SubTasks.Where(st => !st.IsDeleted))
                 .ThenInclude(st => st.AssignedTo)
             .Include(x => x.SubTasks.Where(st => !st.IsDeleted))
                 .ThenInclude(st => st.Activities)
             .Include(x => x.Activities)
             .Where(x => !x.IsDeleted)
             .AsNoTracking()
             .AsSplitQuery()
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
                query = query.Where(x => x.Department == department.Value);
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
            int? department)
        {
            var today = DateTime.UtcNow;
            var query = _context.Tasks
            .Where(x => !x.IsDeleted)
            .AsQueryable();

            if (department.HasValue)
            {
                query = query.Where(x => x.Department == department.Value);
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
            int? department,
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
                query = query.Where(x => x.Department == department.Value);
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
                DeadlineHasTime = x.DeadlineHasTime,
                Priority = x.Priority,
                Status = x.Status,
                CompletedAt = x.CompletedAt,
                CreatedAt = x.CreatedAt,
                WorkingHours = TaskMetricsHelper.GetWorkingHours(x),
                WorkedTime = TaskMetricsHelper.GetWorkingHours(x)
            }).ToList();
        }

        public async Task<List<EmployeePerformanceDto>> GetEmployeePerformanceAsync(
            int? department,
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
                int diff = (7 + ((int)today.DayOfWeek - (int)DayOfWeek.Monday)) % 7;
                fromDate = DateTime.SpecifyKind(today.Date.AddDays(-diff), DateTimeKind.Utc);
                toDate = DateTime.SpecifyKind(fromDate.AddDays(7), DateTimeKind.Utc);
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

            var employees = await employeesQuery
                .AsNoTracking()
                .ToListAsync();
            if (employees.Count == 0)
            {
                return new List<EmployeePerformanceDto>();
            }

            var departmentNames = await _context.Departments
                .AsNoTracking()
                .ToDictionaryAsync(x => x.Id, x => x.DepartmentName);

            var employeeIdArray = employees.Select(employee => employee.Id).ToArray();
            var employeeIds = employeeIdArray.ToHashSet();
            var allTasks = await _context.Tasks
                .Include(t => t.TaskAssignees)
                .AsNoTracking()
                .Where(x => !x.IsDeleted &&
                    ((x.CreatedAt >= fromDate && x.CreatedAt < toDate) ||
                     (x.Status != TaskStatusType.Completed && x.Status != TaskStatusType.Done)))
                .Where(x =>
                    employeeIdArray.Contains(x.AssignedToId) ||
                    x.TaskAssignees.Any(assignee => employeeIdArray.Contains(assignee.EmployeeId)))
                .ToListAsync();

            var tasksByEmployee = new Dictionary<int, List<TaskEntity>>();
            foreach (var task in allTasks)
            {
                foreach (var employeeId in task.TaskAssignees
                    .Select(assignee => assignee.EmployeeId)
                    .Append(task.AssignedToId)
                    .Distinct())
                {
                    if (!employeeIds.Contains(employeeId))
                    {
                        continue;
                    }

                    if (!tasksByEmployee.TryGetValue(employeeId, out var employeeTasks))
                    {
                        employeeTasks = new List<TaskEntity>();
                        tasksByEmployee[employeeId] = employeeTasks;
                    }

                    employeeTasks.Add(task);
                }
            }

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

            double totalRangeDays = Math.Max(1.0, (toDate.Date - fromDate.Date).TotalDays);
            string timelineGranularity;

            if (normalizedPeriod == "this_week" || normalizedPeriod == "today" || filterType == PerformanceFilterType.Weekly || filterType == PerformanceFilterType.Today || (startDate.HasValue && endDate.HasValue && totalRangeDays <= 8))
            {
                timelineGranularity = "day";
            }
            else if ((startDate.HasValue && endDate.HasValue && totalRangeDays <= 35) || normalizedPeriod == "this_month" || normalizedPeriod == "prev_month" || (month.HasValue && !year.HasValue))
            {
                timelineGranularity = "week";
            }
            else
            {
                timelineGranularity = "month";
            }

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
                var empAllTasks = tasksByEmployee.TryGetValue(emp.Id, out var employeeTasks)
                    ? employeeTasks
                    : new List<TaskEntity>();
                var empPeriodTasks = empAllTasks
                    .Where(task => task.CreatedAt >= fromDate && task.CreatedAt < toDate)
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

                // Rates & points calculation matching frontend (0 score when assigned == 0)
                double compRate = assignedCount > 0 ? ((double)completedCount / assignedCount) * 100.0 : 0.0;
                double onTimeRate = completedCount > 0 ? ((double)doneOnTimeCount / completedCount) * 100.0 : 0.0;
                double overdueRatio = assignedCount > 0 ? ((double)overdueCount / assignedCount) * 100.0 : 0.0;
                double lowOverdueRate = assignedCount > 0 ? Math.Max(0.0, 100.0 - overdueRatio) : 0.0;

                int calculatedScore = assignedCount > 0
                    ? Math.Min(100, Math.Max(0, (int)Math.Round(compRate * 0.5 + onTimeRate * 0.3 + lowOverdueRate * 0.2)))
                    : 0;
                int completionRate = (int)Math.Round(compRate);

                // Dynamic Timeline: Day-wise, Week-wise, or Month-wise
                var timeline = new List<MonthlyTimelineItemDto>();

                if (timelineGranularity == "day")
                {
                    int dayCount = Math.Clamp((int)Math.Ceiling(totalRangeDays), 1, 14);
                    for (int d = 0; d < dayCount; d++)
                    {
                        var dStart = fromDate.AddDays(d);
                        var dEnd = dStart.AddDays(1);

                        var dTasks = empAllTasks.Where(t => t.CreatedAt >= dStart && t.CreatedAt < dEnd).ToList();
                        int dAssigned = dTasks.Count;
                        int dCompleted = dTasks.Count(t => t.Status == TaskStatusType.Completed || t.Status == TaskStatusType.Done);
                        int dOverdue = dTasks.Count(t => t.Deadline != default && t.Deadline < today && t.Status != TaskStatusType.Completed && t.Status != TaskStatusType.Done);

                        double dCompRate = dAssigned > 0 ? ((double)dCompleted / dAssigned) * 100.0 : 0.0;
                        double dOverdueRatio = dAssigned > 0 ? ((double)dOverdue / dAssigned) * 100.0 : 0.0;
                        int dScore = dAssigned > 0
                            ? Math.Min(100, Math.Max(0, (int)Math.Round(dCompRate * 0.7 + Math.Max(0.0, 100.0 - dOverdueRatio) * 0.3)))
                            : 0;

                        timeline.Add(new MonthlyTimelineItemDto
                        {
                            Month = dStart.ToString("ddd dd", CultureInfo.InvariantCulture),
                            Key = dStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                            Assigned = dAssigned,
                            Completed = dCompleted,
                            Overdue = dOverdue,
                            Score = dScore
                        });
                    }
                }
                else if (timelineGranularity == "week")
                {
                    int weekCount = 4;
                    double sliceDays = totalRangeDays / 4.0;
                    for (int w = 1; w <= weekCount; w++)
                    {
                        var wStart = fromDate.AddDays((w - 1) * sliceDays);
                        var wEnd = (w == weekCount) ? toDate : fromDate.AddDays(w * sliceDays);

                        var wTasks = empAllTasks.Where(t => t.CreatedAt >= wStart && t.CreatedAt < wEnd).ToList();
                        int wAssigned = wTasks.Count;
                        int wCompleted = wTasks.Count(t => t.Status == TaskStatusType.Completed || t.Status == TaskStatusType.Done);
                        int wOverdue = wTasks.Count(t => t.Deadline != default && t.Deadline < today && t.Status != TaskStatusType.Completed && t.Status != TaskStatusType.Done);

                        double wCompRate = wAssigned > 0 ? ((double)wCompleted / wAssigned) * 100.0 : 0.0;
                        double wOverdueRatio = wAssigned > 0 ? ((double)wOverdue / wAssigned) * 100.0 : 0.0;
                        int wScore = wAssigned > 0
                            ? Math.Min(100, Math.Max(0, (int)Math.Round(wCompRate * 0.7 + Math.Max(0.0, 100.0 - wOverdueRatio) * 0.3)))
                            : 0;

                        timeline.Add(new MonthlyTimelineItemDto
                        {
                            Month = $"Week {w}",
                            Key = $"week-{w}",
                            Assigned = wAssigned,
                            Completed = wCompleted,
                            Overdue = wOverdue,
                            Score = wScore
                        });
                    }
                }
                else // month
                {
                    if (normalizedPeriod == "year_wise" || normalizedPeriod == "yearly" || normalizedPeriod == "this_year" || (year.HasValue && !month.HasValue))
                    {
                        var yStart = new DateTime(targetYear, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                        for (int m = 0; m < 12; m++)
                        {
                            var mDate = yStart.AddMonths(m);
                            var mStart = mDate;
                            var mEnd = mStart.AddMonths(1);

                            var mTasks = empAllTasks.Where(t => t.CreatedAt >= mStart && t.CreatedAt < mEnd).ToList();
                            int mAssigned = mTasks.Count;
                            int mCompleted = mTasks.Count(t => t.Status == TaskStatusType.Completed || t.Status == TaskStatusType.Done);
                            int mOverdue = mTasks.Count(t => t.Deadline != default && t.Deadline < today && t.Status != TaskStatusType.Completed && t.Status != TaskStatusType.Done);

                            double mCompRate = mAssigned > 0 ? ((double)mCompleted / mAssigned) * 100.0 : 0.0;
                            double mOverdueRatio = mAssigned > 0 ? ((double)mOverdue / mAssigned) * 100.0 : 0.0;
                            int mScore = mAssigned > 0
                                ? Math.Min(100, Math.Max(0, (int)Math.Round(mCompRate * 0.7 + Math.Max(0.0, 100.0 - mOverdueRatio) * 0.3)))
                                : 0;

                            timeline.Add(new MonthlyTimelineItemDto
                            {
                                Month = mDate.ToString("MMM", CultureInfo.InvariantCulture),
                                Key = mDate.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                                Assigned = mAssigned,
                                Completed = mCompleted,
                                Overdue = mOverdue,
                                Score = mScore
                            });
                        }
                    }
                    else if (startDate.HasValue && endDate.HasValue)
                    {
                        var mStartAnchor = new DateTime(fromDate.Year, fromDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                        var mEndAnchor = new DateTime(toDate.AddDays(-1).Year, toDate.AddDays(-1).Month, 1, 0, 0, 0, DateTimeKind.Utc);
                        int monthsCount = ((mEndAnchor.Year - mStartAnchor.Year) * 12) + mEndAnchor.Month - mStartAnchor.Month + 1;
                        monthsCount = Math.Clamp(monthsCount, 1, 12);

                        for (int m = 0; m < monthsCount; m++)
                        {
                            var mDate = mStartAnchor.AddMonths(m);
                            var mStart = mDate;
                            var mEnd = mStart.AddMonths(1);

                            var mTasks = empAllTasks.Where(t => t.CreatedAt >= mStart && t.CreatedAt < mEnd).ToList();
                            int mAssigned = mTasks.Count;
                            int mCompleted = mTasks.Count(t => t.Status == TaskStatusType.Completed || t.Status == TaskStatusType.Done);
                            int mOverdue = mTasks.Count(t => t.Deadline != default && t.Deadline < today && t.Status != TaskStatusType.Completed && t.Status != TaskStatusType.Done);

                            double mCompRate = mAssigned > 0 ? ((double)mCompleted / mAssigned) * 100.0 : 0.0;
                            double mOverdueRatio = mAssigned > 0 ? ((double)mOverdue / mAssigned) * 100.0 : 0.0;
                            int mScore = mAssigned > 0
                                ? Math.Min(100, Math.Max(0, (int)Math.Round(mCompRate * 0.7 + Math.Max(0.0, 100.0 - mOverdueRatio) * 0.3)))
                                : 0;

                            timeline.Add(new MonthlyTimelineItemDto
                            {
                                Month = mDate.ToString("MMM", CultureInfo.InvariantCulture),
                                Key = mDate.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                                Assigned = mAssigned,
                                Completed = mCompleted,
                                Overdue = mOverdue,
                                Score = mScore
                            });
                        }
                    }
                    else
                    {
                        for (int m = 5; m >= 0; m--)
                        {
                            var mDate = timelineAnchor.AddMonths(-m);
                            var mStart = new DateTime(mDate.Year, mDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                            var mEnd = mStart.AddMonths(1);

                            var mTasks = empAllTasks.Where(t => t.CreatedAt >= mStart && t.CreatedAt < mEnd).ToList();
                            int mAssigned = mTasks.Count;
                            int mCompleted = mTasks.Count(t => t.Status == TaskStatusType.Completed || t.Status == TaskStatusType.Done);
                            int mOverdue = mTasks.Count(t => t.Deadline != default && t.Deadline < today && t.Status != TaskStatusType.Completed && t.Status != TaskStatusType.Done);

                            double mCompRate = mAssigned > 0 ? ((double)mCompleted / mAssigned) * 100.0 : 0.0;
                            double mOverdueRatio = mAssigned > 0 ? ((double)mOverdue / mAssigned) * 100.0 : 0.0;
                            int mScore = mAssigned > 0
                                ? Math.Min(100, Math.Max(0, (int)Math.Round(mCompRate * 0.7 + Math.Max(0.0, 100.0 - mOverdueRatio) * 0.3)))
                                : 0;

                            timeline.Add(new MonthlyTimelineItemDto
                            {
                                Month = mDate.ToString("MMM", CultureInfo.InvariantCulture),
                                Key = mDate.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                                Assigned = mAssigned,
                                Completed = mCompleted,
                                Overdue = mOverdue,
                                Score = mScore
                            });
                        }
                    }
                }

                // Delta comparison
                int currentScore = calculatedScore;
                int prevScore = (timeline.Count > 1 && assignedCount > 0) ? timeline[^2].Score : currentScore;
                int delta = assignedCount > 0 ? (currentScore - prevScore) : 0;
                string scoreDelta = delta >= 0 ? $"+{delta}.0 vs previous" : $"{delta}.0 vs previous";
                string deltaType = delta >= 0 ? "up" : "down";

                // Avatar color
                int colorIndex = Math.Abs(emp.Id) % avatarColors.Length;
                string avatarColor = avatarColors[colorIndex];

                // Department Name
                var deptName = departmentNames.TryGetValue(emp.Department, out var departmentName)
                    ? departmentName
                    : emp.Department.ToString();

                string designationName = emp.Designation;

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
            int? department,
            int? employeeId,
            string? filterType,
            int? month,
            int? year,
            DateTime? startDate,
            DateTime? endDate,
            DateTime now,
            bool summaryOnly = false)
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

                    case "this-week":
                        int diffTw = (7 + ((int)today.DayOfWeek - (int)DayOfWeek.Monday)) % 7;
                        fromDate = today.AddDays(-diffTw);
                        toDate = fromDate.AddDays(7);
                        filterLabel = $"{fromDate:dd MMM} - {toDate.AddDays(-1):dd MMM yyyy} (This Week)";
                        break;

                    case "weekly":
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

                    case "last-6-months":
                    case "6-months":
                        var currentMonthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                        fromDate = currentMonthStart.AddMonths(-5);
                        toDate = currentMonthStart.AddMonths(1);
                        filterLabel = "Last 6 Months";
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

            var employees = await employeesQuery
                .AsNoTracking()
                .ToListAsync();
            var departmentNames = await _context.Departments
                .AsNoTracking()
                .ToDictionaryAsync(x => x.Id, x => x.DepartmentName);

            var tasksQuery = _context.Tasks
                .Include(t => t.TaskAssignees)
                .AsNoTracking()
                .Where(x => !x.IsDeleted);

            if (!summaryOnly)
            {
                tasksQuery = tasksQuery.Include(t => t.Activities);
            }

            if (normalizedFilter != "all" && normalizedFilter != "all-time")
            {
                tasksQuery = tasksQuery.Where(x => x.CreatedAt >= fromDate && x.CreatedAt < toDate);
            }

            if (department.HasValue && (!employeeId.HasValue || employeeId.Value <= 0))
                tasksQuery = tasksQuery.Where(x => x.Department == department.Value);

            var tasks = await tasksQuery
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            var tasksByEmployee = new Dictionary<int, List<TaskEntity>>();
            foreach (var task in tasks)
            {
                foreach (var assigneeId in task.TaskAssignees
                    .Select(assignee => assignee.EmployeeId)
                    .Append(task.AssignedToId)
                    .Distinct())
                {
                    if (!tasksByEmployee.TryGetValue(assigneeId, out var employeeTasks))
                    {
                        employeeTasks = new List<TaskEntity>();
                        tasksByEmployee[assigneeId] = employeeTasks;
                    }

                    employeeTasks.Add(task);
                }
            }

            bool IsCompletedOnTime(TaskEntity task) =>
                TaskMetricsHelper.IsTaskCompleted(task.Status) &&
                (task.Deadline == default || (task.CompletedAt ?? task.CreatedAt) <= task.Deadline);

            bool IsCompletedOverdue(TaskEntity task) =>
                TaskMetricsHelper.IsTaskCompleted(task.Status) &&
                task.Deadline != default &&
                (task.CompletedAt ?? task.CreatedAt) > task.Deadline;

            bool IsOpenOverdue(TaskEntity task) =>
                !TaskMetricsHelper.IsTaskCompleted(task.Status) &&
                task.Deadline != default &&
                task.Deadline < today;

            // Determine whether this is daily, weekly, or monthly
            double totalReportDays = Math.Max(1.0, (toDate - fromDate).TotalDays);
            string granularity;
            if (normalizedFilter == "today" || normalizedFilter == "this-week" || normalizedFilter == "weekly" || normalizedFilter == "last-7-days" || (startDate.HasValue && endDate.HasValue && totalReportDays <= 8))
            {
                granularity = "day";
            }
            else if (month.HasValue || normalizedFilter == "this-month" || normalizedFilter == "prev-month" || normalizedFilter == "monthly" || normalizedFilter == "1-month" || normalizedFilter == "last-30-days" || (startDate.HasValue && endDate.HasValue && totalReportDays <= 35))
            {
                granularity = "week";
            }
            else
            {
                granularity = "month";
            }

            string periodAtAGlanceTitle = (granularity == "day") ? "THE WEEK AT A GLANCE" : (granularity == "week" ? "THE MONTH AT A GLANCE" : "THE PERIOD AT A GLANCE");
            string trendSectionTitle = (granularity == "day") ? "DAILY DELIVERY TREND" : (granularity == "week" ? "WEEKLY DELIVERY TREND" : "MONTHLY DELIVERY TREND");
            string trendSectionSubtitle = (granularity == "day") ? "Tasks completed each day" : (granularity == "week" ? "Tasks completed each week" : "Tasks completed each month");
            string trendColumnHeader = (granularity == "day") ? "DAY" : (granularity == "week" ? "WEEK" : "MONTH");

            var employeeReports = new List<EmployeeReportItemDto>();

            foreach (var emp in employees)
            {
                var empTasks = tasksByEmployee.TryGetValue(emp.Id, out var employeeTasks)
                    ? employeeTasks
                    : new List<TaskEntity>();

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
                    bool isOnTime = IsCompletedOnTime(t);
                    bool isOverdue = IsCompletedOverdue(t);
                    bool isPendingOverdue = IsOpenOverdue(t);
                    bool isInProgress = (t.Status == TaskStatusType.InProgress);
                    bool isPending = !isCompleted && !isInProgress && !isPendingOverdue;

                    double taskHours = summaryOnly
                        ? 0
                        : TaskMetricsHelper.CalculateTotalWorkingHours(t, now);
                    totalEmpHours += taskHours;

                    if (isOnTime) completedOnTimeCount++;
                    if (isOverdue) completedOverdueCount++;
                    if (isInProgress) inProgressCount++;
                    if (isPending) pendingCount++;
                    if (isPendingOverdue) pendingOverdueCount++;

                    if (!summaryOnly)
                    {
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
                }

                int completedTotal = completedOnTimeCount + completedOverdueCount;
                int doneOnTime = completedOnTimeCount;
                int overdueTotal = pendingOverdueCount;

                // Rates & Points matching Frontend EmployeeDetailPanel.jsx (0 score when assigned == 0)
                double compRateNum = empTasks.Count > 0 ? ((double)completedTotal / empTasks.Count) * 100.0 : 0.0;
                double compRate = Math.Round(compRateNum, 1);
                double compPts = Math.Round(compRateNum * 0.5, 1);

                double onTimeRateNum = completedTotal > 0 ? ((double)doneOnTime / completedTotal) * 100.0 : 0.0;
                double onTimeRate = Math.Round(onTimeRateNum, 1);
                double onTimePts = Math.Round(onTimeRateNum * 0.3, 1);

                double overdueRatio = empTasks.Count > 0 ? ((double)overdueTotal / empTasks.Count) * 100.0 : 0.0;
                double lowOverdueRateNum = empTasks.Count > 0 ? Math.Max(0.0, 100.0 - overdueRatio) : 0.0;
                double lowOverdueRate = Math.Round(lowOverdueRateNum, 1);
                double lowOverduePts = Math.Round(lowOverdueRateNum * 0.2, 1);

                int calcScore = empTasks.Count > 0
                    ? Math.Clamp((int)Math.Round(compPts + onTimePts + lowOverduePts), 0, 100)
                    : 0;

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

                // Trend buckets follow the same created-task cohorts as the performance dashboard.
                var weeklyTrends = new List<WeeklyDeliveryTrendDto>();
                (int Assigned, int Completed, int Overdue, double Hours) GetSliceStats(DateTime sliceStart, DateTime sliceEnd)
                {
                    var sliceTasks = empTasks
                        .Where(t => t.CreatedAt >= sliceStart && t.CreatedAt < sliceEnd)
                        .ToList();

                    return (
                        sliceTasks.Count,
                        sliceTasks.Count(t => TaskMetricsHelper.IsTaskCompleted(t.Status)),
                        sliceTasks.Count(IsOpenOverdue),
                        sliceTasks.Sum(t => TaskMetricsHelper.CalculateTotalWorkingHours(t, now)));
                }

                if (!summaryOnly && granularity == "day")
                {
                    int dayCount = Math.Max(1, (int)Math.Ceiling((toDate - fromDate).TotalDays));
                    if (dayCount > 14) dayCount = 7;

                    for (int d = 0; d < dayCount; d++)
                    {
                        var dStart = fromDate.Date.AddDays(d);
                        var dEnd = dStart.AddDays(1);

                        var dayStats = GetSliceStats(dStart, dEnd);

                        int dScore = dayStats.Assigned > 0
                            ? Math.Clamp((int)Math.Round(((double)dayStats.Completed / dayStats.Assigned) * 70.0 + (100.0 - ((double)dayStats.Overdue / dayStats.Assigned) * 100.0) * 0.3), 0, 100)
                            : 0;

                        weeklyTrends.Add(new WeeklyDeliveryTrendDto
                        {
                            WeekLabel = dStart.ToString("ddd, dd MMM", CultureInfo.InvariantCulture),
                            AssignedCount = dayStats.Assigned,
                            CompletedCount = dayStats.Completed,
                            OverdueCount = dayStats.Overdue,
                            Score = dScore,
                            TrackedHours = Math.Round(dayStats.Hours, 2),
                            FormattedTrackedTime = TaskMetricsHelper.FormatWorkingTime(dayStats.Hours)
                        });
                    }
                }
                else if (!summaryOnly && granularity == "week")
                {
                    var totalPeriodDays = Math.Max(1, (toDate - fromDate).TotalDays);
                    var weekSliceDays = totalPeriodDays / 4.0;

                    for (int w = 1; w <= 4; w++)
                    {
                        var wStart = fromDate.AddDays((w - 1) * weekSliceDays);
                        var wEnd = (w == 4) ? toDate : fromDate.AddDays(w * weekSliceDays);

                        var weekStats = GetSliceStats(wStart, wEnd);

                        int wScore = weekStats.Assigned > 0
                            ? Math.Clamp((int)Math.Round(((double)weekStats.Completed / weekStats.Assigned) * 70.0 + (100.0 - ((double)weekStats.Overdue / weekStats.Assigned) * 100.0) * 0.3), 0, 100)
                            : 0;

                        weeklyTrends.Add(new WeeklyDeliveryTrendDto
                        {
                            WeekLabel = $"Week {w}",
                            AssignedCount = weekStats.Assigned,
                            CompletedCount = weekStats.Completed,
                            OverdueCount = weekStats.Overdue,
                            Score = wScore,
                            TrackedHours = Math.Round(weekStats.Hours, 2),
                            FormattedTrackedTime = TaskMetricsHelper.FormatWorkingTime(weekStats.Hours)
                        });
                    }
                }
                else if (!summaryOnly)
                {
                    int sliceCount = 6;
                    if (normalizedFilter == "last-3-months" || normalizedFilter == "3-months") sliceCount = 3;
                    else if (normalizedFilter == "last-4-months" || normalizedFilter == "4-months") sliceCount = 4;
                    else if (normalizedFilter == "this-year" || normalizedFilter == "year-wise" || normalizedFilter == "last-year" || normalizedFilter == "yearly") sliceCount = 12;
                    else if (startDate.HasValue && endDate.HasValue)
                    {
                        var mStartAnchor = new DateTime(fromDate.Year, fromDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                        var mEndAnchor = new DateTime(toDate.Year, toDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                        sliceCount = Math.Clamp(((mEndAnchor.Year - mStartAnchor.Year) * 12) + mEndAnchor.Month - mStartAnchor.Month + 1, 1, 12);
                    }
                    else sliceCount = 6;

                    var endAnchor = toDate.AddDays(-1);
                    for (int m = sliceCount - 1; m >= 0; m--)
                    {
                        var mDate = endAnchor.AddMonths(-m);
                        var mStart = new DateTime(mDate.Year, mDate.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                        var mEnd = mStart.AddMonths(1);

                        var monthStats = GetSliceStats(mStart, mEnd);

                        int mScore = monthStats.Assigned > 0
                            ? Math.Clamp((int)Math.Round(((double)monthStats.Completed / monthStats.Assigned) * 70.0 + (100.0 - ((double)monthStats.Overdue / monthStats.Assigned) * 100.0) * 0.3), 0, 100)
                            : 0;

                        weeklyTrends.Add(new WeeklyDeliveryTrendDto
                        {
                            WeekLabel = mDate.ToString("MMM", CultureInfo.InvariantCulture),
                            AssignedCount = monthStats.Assigned,
                            CompletedCount = monthStats.Completed,
                            OverdueCount = monthStats.Overdue,
                            Score = mScore,
                            TrackedHours = Math.Round(monthStats.Hours, 2),
                            FormattedTrackedTime = TaskMetricsHelper.FormatWorkingTime(monthStats.Hours)
                        });
                    }
                }

                int previousScore = weeklyTrends.Count > 1 && empTasks.Count > 0
                    ? weeklyTrends[^2].Score
                    : calcScore;
                int scoreDelta = empTasks.Count > 0 ? calcScore - previousScore : 0;
                string scoreDeltaLabel = scoreDelta >= 0
                    ? $"+{scoreDelta}.0 vs previous"
                    : $"{scoreDelta}.0 vs previous";
                var departmentName = departmentNames.TryGetValue(emp.Department, out var name)
                    ? name
                    : emp.Department.ToString();

                employeeReports.Add(new EmployeeReportItemDto
                {
                    EmployeeId = emp.Id,
                    EmployeeCode = $"EMP{emp.Id:D3}",
                    EmployeeName = $"{emp.FirstName} {emp.LastName}".Trim(),
                    Email = emp.Email ?? string.Empty,
                    Department = emp.Department,
                    DepartmentName = departmentName,
                    Designation = emp.Designation,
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
                    ScoreDelta = scoreDeltaLabel,
                    DeltaType = scoreDelta >= 0 ? "up" : "down",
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
                    IsMonthlyTrend = (granularity == "month"),
                    TrendSectionTitle = trendSectionTitle,
                    TrendSectionSubtitle = trendSectionSubtitle,
                    TrendColumnHeader = trendColumnHeader,
                    PeriodAtAGlanceTitle = periodAtAGlanceTitle,
                    WeeklyTrends = weeklyTrends,
                    Tasks = taskDetails
                });
            }

            if (summaryOnly)
            {
                return new TaskReportDto
                {
                    Summary = new ReportPeriodSummaryDto { FilterLabel = filterLabel },
                    EmployeeReports = employeeReports
                };
            }

            // Overall Summary
            int totalTasks = tasks.Count;
            int totalCompleted = tasks.Count(t => TaskMetricsHelper.IsTaskCompleted(t.Status));
            int totalOnTime = tasks.Count(IsCompletedOnTime);
            int totalOverdue = tasks.Count(IsCompletedOverdue);
            int totalInProgress = tasks.Count(t => t.Status == TaskStatusType.InProgress);
            int totalPendingOverdue = tasks.Count(IsOpenOverdue);
            int totalPending = tasks.Count(t => !TaskMetricsHelper.IsTaskCompleted(t.Status) && t.Status != TaskStatusType.InProgress && !IsOpenOverdue(t));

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
                IsMonthlyTrend = (granularity == "month"),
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
                    CompletedOnTime = g.Count(IsCompletedOnTime),
                    CompletedOverdue = g.Count(IsCompletedOverdue),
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
