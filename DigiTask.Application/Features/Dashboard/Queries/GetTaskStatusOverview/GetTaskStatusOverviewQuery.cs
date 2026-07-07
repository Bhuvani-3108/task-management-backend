using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Dashboard.Queries.GetTaskStatusOverview
{
    public class GetTaskStatusOverviewQuery
        : IRequest<TaskStatusOverviewDto>
    {
        public int EmployeeId { get; set; }

        public RoleType Role { get; set; }
        public DepartmentType? Department { get; set; }

    }

    public class GetTaskStatusOverviewQueryHandler
        : IRequestHandler<GetTaskStatusOverviewQuery, TaskStatusOverviewDto>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IEmployeeRepository _employeeRepository;

        public GetTaskStatusOverviewQueryHandler(
            IEmployeeRepository employeeRepository,
            ITaskRepository taskRepository)
        {
            _taskRepository = taskRepository;
            _employeeRepository = employeeRepository;
        }
       

        public async Task<TaskStatusOverviewDto> Handle(
            GetTaskStatusOverviewQuery request,
            CancellationToken cancellationToken)
        {
            //return await _taskRepository
            //    .GetTaskStatusOverviewAsync(request.Department);
            return await _taskRepository.GetTaskStatusOverviewAsync(
    request.Department);
        }
    }
}