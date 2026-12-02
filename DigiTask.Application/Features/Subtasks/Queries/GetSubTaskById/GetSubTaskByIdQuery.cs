using DigiTask.Application.Common.Helpers;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using MediatR;

namespace DigiTask.Application.Features.SubTasks.Queries.GetSubTaskById
{
    public class GetSubTaskByIdQuery : IRequest<SubTaskDto>
    {
        public int Id { get; set; }
    }

    public class GetSubTaskByIdQueryHandler
        : IRequestHandler<GetSubTaskByIdQuery, SubTaskDto>
    {
        private readonly ISubTaskRepository _subTaskRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IUserDisplayService _userDisplayService;

        public GetSubTaskByIdQueryHandler(
            ISubTaskRepository subTaskRepository,
            IEmployeeRepository employeeRepository,
            IUserDisplayService userDisplayService)
        {
            _subTaskRepository = subTaskRepository;
            _employeeRepository = employeeRepository;
            _userDisplayService = userDisplayService;
        }

        public async Task<SubTaskDto> Handle(
            GetSubTaskByIdQuery request,
            CancellationToken cancellationToken)
        {
            var subTask =
                await _subTaskRepository.GetByIdAsync(request.Id);

            if (subTask is null)
                throw new KeyNotFoundException(
                    "Sub task not found.");

            var activities = new List<SubTaskActivityDto>();

            foreach (var activity in subTask.Activities.OrderByDescending(x => x.CreatedAt))
            {
                var changedByName = await _userDisplayService.GetUserDisplayName(
                    activity.ChangedById,
                    activity.ChangedByRole);

                string? assignedToName = null;

                if (activity.AssignedTo != null)
                {
                    assignedToName = $"{activity.AssignedTo.FirstName} {activity.AssignedTo.LastName}";
                }

                activities.Add(new SubTaskActivityDto
                {
                    Id = activity.Id,
                    ActivityType = activity.ActivityType,
                    ChangedById = activity.ChangedById,
                    ChangedByName = changedByName,

                    AssignedToId = activity.AssignedToId,
                    AssignedToName = assignedToName,

                    OldValue = activity.OldValue,
                    NewValue = activity.NewValue,
                    CreatedAt = activity.CreatedAt
                });
            }


            var employee =
                await _employeeRepository.GetByIdAsync(
                    subTask.AssignedToId);

            return new SubTaskDto
            {
                Id = subTask.Id,
                TaskId = subTask.TaskId,
                SubTaskName = subTask.SubTaskName,

                AssignedToId = subTask.AssignedToId,
                AssignedToName = employee != null
                    ? $"{employee.FirstName} {employee.LastName}"
                    : string.Empty,

                Deadline = subTask.Deadline,
                DeadlineHasTime = subTask.DeadlineHasTime,
                Priority = subTask.Priority,
                Description = subTask.Description,
                Status = subTask.Status,

                CreatedAt = subTask.CreatedAt,
                StartedAt = subTask.StartedAt,
                CompletedAt = subTask.CompletedAt,

                WorkedHours = subTask.WorkedHours,
                WorkedTime = TaskMetricsHelper.GetWorkingHours(subTask),
                WorkingHours = TaskMetricsHelper.GetWorkingHours(subTask),
                Activities = activities,

            };
        }
    }
}