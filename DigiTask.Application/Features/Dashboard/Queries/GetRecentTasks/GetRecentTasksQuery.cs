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
        public int Count { get; set; } = 10;

    }

    public class GetRecentTasksQueryHandler
        : IRequestHandler<GetRecentTasksQuery, List<RecentTaskDto>>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IEmployeeRepository _employeeRepository;


        public GetRecentTasksQueryHandler(
            IEmployeeRepository employeeRepository,
            ITaskRepository taskRepository)
        {
            _taskRepository = taskRepository;
            _employeeRepository = employeeRepository;
        }

        public async Task<List<RecentTaskDto>> Handle(
            GetRecentTasksQuery request,
            CancellationToken cancellationToken)
        {
            return await _taskRepository
                .GetRecentTasksAsync(request.Count, null);
        }
    }
}