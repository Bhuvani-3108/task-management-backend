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

        //public async Task<List<RecentTaskDto>> Handle(
        //    GetRecentTasksQuery request,
        //    CancellationToken cancellationToken)
        //{
        //    return await _taskRepository
        //        .GetRecentTasksAsync(request.Count, null);
        //}


        public async Task<List<RecentTaskDto>> Handle(
    GetRecentTasksQuery request,
    CancellationToken cancellationToken)
        {
            var recentTasks = await _taskRepository
                .GetRecentTasksAsync(request.Count, null);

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