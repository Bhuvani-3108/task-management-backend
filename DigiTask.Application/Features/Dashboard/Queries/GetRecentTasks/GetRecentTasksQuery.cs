using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Dashboard.Queries.GetRecentTasks
{
    public class GetRecentTasksQuery
        : IRequest<List<RecentTaskDto>>
    {
        public int EmployeeId { get; set; }
        public RoleType Role { get; set; }
        public DepartmentType? Department { get; set; }

        public int? AssigneeId { get; set; }


    }

    public class GetRecentTasksQueryHandler
        : IRequestHandler<GetRecentTasksQuery, List<RecentTaskDto>>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IUserDisplayService _userDisplayService;

        public GetRecentTasksQueryHandler(
            IEmployeeRepository employeeRepository,
            ITaskRepository taskRepository,
            IUserDisplayService userDisplayService)
        {
            _taskRepository = taskRepository;
            _employeeRepository = employeeRepository;
            _userDisplayService = userDisplayService; 
        }

        public async Task<List<RecentTaskDto>> Handle(
      GetRecentTasksQuery request,
      CancellationToken cancellationToken)
        {
            DepartmentType? department = null;
            int? assigneeId = request.AssigneeId;

            if (request.Role == RoleType.SuperAdmin)
            {
                department = request.Department;
            }
            else
            {
                var employee = await _employeeRepository
                    .GetByIdAsync(request.EmployeeId);

                if (employee == null)
                    throw new KeyNotFoundException("Employee not found.");

                department = employee.Department;

                if (request.Role == RoleType.Employee)
                {
                    assigneeId = request.EmployeeId;
                }
            }

            var recentTasks = await _taskRepository
                .GetRecentTasksAsync(department, assigneeId);

            foreach (var task in recentTasks)
            {
                task.AssignedBy = await _userDisplayService.GetUserDisplayName(
                    task.AssignedById,
                    task.AssignedByRole);
            }

            return recentTasks;
        }
    }
}