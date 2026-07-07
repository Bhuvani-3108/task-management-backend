using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Dashboard.Queries.GetDashboardSummary
{
    public class GetDashboardSummaryQuery : IRequest<DashboardSummaryDto>
    {
        public int EmployeeId { get; set; }

        public RoleType Role { get; set; }
    }

    public class GetDashboardSummaryHandler
        : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IEmployeeRepository _employeeRepository;

        public GetDashboardSummaryHandler(
            ITaskRepository taskRepository,
            IEmployeeRepository employeeRepository)
        {
            _taskRepository = taskRepository;
            _employeeRepository = employeeRepository;
        }

        public async Task<DashboardSummaryDto> Handle(
            GetDashboardSummaryQuery request,
            CancellationToken cancellationToken)
        {
            var totalEmployees =
                await _employeeRepository.GetTotalEmployeesCountAsync();

            var totalTasks =
                await _taskRepository.GetTotalTasksCountAsync();

            var completedTasks =
                await _taskRepository.GetCompletedTasksCountAsync();

            //var pendingTasks =
            //    await _taskRepository.GetPendingTasksCountAsync();
            //        var highPriorityTasks =
            //await _taskRepository.GetHighPriorityTasksCountAsync();

            var highPriorityOverdueTasks =
            await _taskRepository.GetHighPriorityOverdueTasksCountAsync();

            var activeTasks =
                await _taskRepository.GetActiveTasksCountAsync();

            var overdueTasks =
                await _taskRepository.GetOverdueTasksCountAsync();

            return new DashboardSummaryDto
            {
                TotalEmployees = totalEmployees,
                TotalTasks = totalTasks,
                ActiveTasks = activeTasks,
                CompletedTasks = completedTasks,
                //PendingTasks = pendingTasks,
                //HighPriorityTasks= highPriorityTasks,
                HighPriorityOverdueTasks = highPriorityOverdueTasks,
                OverdueTasks = overdueTasks,
                CompletionPercentage = totalTasks == 0
                    ? 0
                    : Math.Round((double)completedTasks / totalTasks * 100, 2)
            };
        }
    }
}