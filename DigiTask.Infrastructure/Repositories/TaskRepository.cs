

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
             .Include(x => x.SubTasks)
             .Where(x => !x.IsDeleted)
             .AsQueryable();

            if (assignedToMe && userId.HasValue)
            {
                query = query.Where(x =>
                    x.TaskAssignees.Any(a => a.EmployeeId == userId));
            }

            if (assignedToIds != null && assignedToIds.Any())
            {
                query = query.Where(x =>
                    x.TaskAssignees.Any(a => assignedToIds.Contains(a.EmployeeId)));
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
    int count,
    DepartmentType? department)        {
            
            var query = _context.Tasks
                .Include(x => x.AssignedTo)
                .Include(x => x.AssignedBy)
                .Where(x => !x.IsDeleted)
                .AsQueryable();

            if (department.HasValue)
            {
                query = query.Where(x => x.Department == department);
            }

            return await query
                            .OrderByDescending(x => x.CreatedAt)
                .Take(count)
                .Select(x => new RecentTaskDto
                {
                    TaskId = x.Id,
                    TaskName = x.TaskName,

                    AssignedTo =
                        x.AssignedTo.FirstName + " " +
                        x.AssignedTo.LastName,

                    AssignedBy =
                        x.AssignedBy.FirstName + " " +
                        x.AssignedBy.LastName,

                    Deadline = x.Deadline,
                    Priority = x.Priority,
                    Status = x.Status,
                    CreatedAt = x.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<List<EmployeePerformanceDto>> GetEmployeePerformanceAsync(
            DepartmentType? department,
            PerformanceFilterType filterType)
        {
            var today = DateTime.UtcNow;

            DateTime fromDate = filterType switch
            {
                PerformanceFilterType.Today => today.Date,
                PerformanceFilterType.Weekly => today.AddDays(-7),
                PerformanceFilterType.Monthly => new DateTime(
                    today.Year,
                    today.Month,
                    1),

                _ => new DateTime(
                    today.Year,
                    today.Month,
                    1)
            };

            var employeesQuery = _context.Employees.AsQueryable();

            if (department.HasValue)
                employeesQuery = employeesQuery.Where(x => x.Department == department);

            var employees = await employeesQuery.ToListAsync();

            var tasks = await _context.Tasks
                .Where(x => !x.IsDeleted && x.CreatedAt >= fromDate)
                .ToListAsync();

            var result = new List<EmployeePerformanceDto>();

            foreach (var emp in employees)
            {
                var empTasks = tasks.Where(t => t.AssignedToId == emp.Id).ToList();

                result.Add(new EmployeePerformanceDto
                {
                    EmployeeId = emp.Id,
                    EmployeeName = emp.FirstName + " " + emp.LastName,

                    AssignedTasks = empTasks.Count,

                    CompletedTasks = empTasks.Count(t =>
                        t.Status == TaskStatusType.Completed),

                    OverdueTasks = empTasks.Count(t =>
                        t.Deadline < today &&
                        t.Status != TaskStatusType.Completed),

                    UnassignedTasks = 0
                });
            }

            var unassigned = tasks.Where(t => t.AssignedToId == 0 || t.AssignedToId == null);

            if (unassigned.Any())
            {
                result.Add(new EmployeePerformanceDto
                {
                    EmployeeId = null,
                    EmployeeName = "Unassigned Tasks",
                    AssignedTasks = 0,
                    CompletedTasks = 0,
                    OverdueTasks = unassigned.Count(t => t.Deadline < today),
                    UnassignedTasks = unassigned.Count()
                });
            }

            return result;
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