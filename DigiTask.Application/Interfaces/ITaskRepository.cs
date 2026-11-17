
using DigiTask.Application.DTOs;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;

namespace DigiTask.Application.Interfaces
{
    public interface ITaskRepository
    {
        Task<TaskEntity> CreateAsync(TaskEntity task);

        Task<(IEnumerable<TaskEntity> Items, int TotalCount)> GetAllAsync(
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
               DateTime? toDate = null);

        Task<TaskEntity?> GetByIdAsync(int id);

        Task UpdateAsync(TaskEntity task);

        Task DeleteAsync(TaskEntity task);

        Task<int> GetTotalTasksCountAsync();

        Task<int> GetCompletedTasksCountAsync();
        Task<int> GetHighPriorityOverdueTasksCountAsync();
        Task<int> GetActiveTasksCountAsync();
        //Task<List<RecentTaskDto>> GetRecentTasksAsync(int count);
        Task<List<RecentTaskDto>> GetRecentTasksAsync(
            DepartmentType? department,
            int? assigneeId);
        //Task<TaskStatusOverviewDto> GetTaskStatusOverviewAsync();

        Task<TaskStatusOverviewDto> GetTaskStatusOverviewAsync(
    DepartmentType? department);
        Task<int> GetOverdueTasksCountAsync();

        Task<List<EmployeePerformanceDto>> GetEmployeePerformanceAsync(
          DepartmentType? department,
          int? targetEmployeeId,
          PerformanceFilterType filterType,
          int? month = null,
          int? year = null,
          DateTime? startDate = null,
          DateTime? endDate = null,
          string? period = null);

        Task<TaskReportDto> GetTaskReportAsync(
            DepartmentType? department,
            int? employeeId,
            string? filterType,
            int? month,
            int? year,
            DateTime? startDate,
            DateTime? endDate,
            DateTime now);

        Task<TaskEntity?> GetByIdWithAssigneesAsync(int id);

    }
}