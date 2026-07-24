using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using MediatR;

namespace DigiTask.Application.Features.Tasks.Queries.GetTaskById
{
    public class GetTaskByIdQuery : IRequest<TaskDto>
    {
        public int Id { get; set; }
    }

    public class GetTaskByIdQueryHandler
        : IRequestHandler<GetTaskByIdQuery, TaskDto>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IUserDisplayService _userDisplayService;

        public GetTaskByIdQueryHandler(
       ITaskRepository taskRepository,
       IUserDisplayService userDisplayService)
        {
            _taskRepository = taskRepository;
            _userDisplayService = userDisplayService;
        }

        public async Task<TaskDto> Handle(
            GetTaskByIdQuery request,
            CancellationToken cancellationToken)
        {
            var task = await _taskRepository.GetByIdWithAssigneesAsync(request.Id);

            if (task is null)
            {
                throw new KeyNotFoundException("Task not found.");
            }


            var assignedByName =
                await _userDisplayService.GetUserDisplayName(
                    task.AssignedById,
                    task.AssignedByRole);

            var activities = new List<TaskActivityDto>();

            foreach (var activity in task.Activities.OrderByDescending(x => x.CreatedAt))
            {
                var changedByName = await _userDisplayService.GetUserDisplayName(
                    activity.ChangedById,
                    activity.ChangedByRole);

                activities.Add(new TaskActivityDto
                {
                    Id = activity.Id,
                    ActivityType = activity.ActivityType,
                    ChangedById = activity.ChangedById,
                    AssignedToId = activity.AssignedToId,
                    ChangedByName = changedByName,

                    AssignedToName = activity.AssignedTo != null
                        ? $"{activity.AssignedTo.FirstName} {activity.AssignedTo.LastName}"
                        : null,

                    OldValue = activity.OldValue,
                    NewValue = activity.NewValue,
                    CreatedAt = activity.CreatedAt
                });
            }


            var subTasks = new List<SubTaskDto>();

            foreach (var st in task.SubTasks)
            {
                var subTaskActivities = new List<SubTaskActivityDto>();

                foreach (var a in st.Activities.OrderByDescending(x => x.CreatedAt))
                {
                    var changedByName = await _userDisplayService.GetUserDisplayName(
                        a.ChangedById,
                        a.ChangedByRole);

                    subTaskActivities.Add(new SubTaskActivityDto
                    {
                        Id = a.Id,
                        ActivityType = a.ActivityType,
                        ChangedById = a.ChangedById,
                        ChangedByName = changedByName,
                        AssignedToId = a.AssignedToId,
                        AssignedToName = a.AssignedTo != null
                            ? $"{a.AssignedTo.FirstName} {a.AssignedTo.LastName}"
                            : null,
                        OldValue = a.OldValue,
                        NewValue = a.NewValue,
                        CreatedAt = a.CreatedAt
                    });
                }

                subTasks.Add(new SubTaskDto
                {
                    Id = st.Id,
                    TaskId = st.TaskId,
                    SubTaskName = st.SubTaskName,
                    AssignedToId = st.AssignedToId,
                    AssignedToName = st.AssignedTo != null
                        ? $"{st.AssignedTo.FirstName} {st.AssignedTo.LastName}"
                        : string.Empty,
                    Deadline = st.Deadline,
                    Priority = st.Priority,
                    Description = st.Description,
                    Status = st.Status,
                    CreatedAt = st.CreatedAt,
                    StartedAt = st.StartedAt,
                    CompletedAt = st.CompletedAt,
                    WorkedTime = st.StartedAt.HasValue && st.CompletedAt.HasValue
                        ? (st.CompletedAt.Value - st.StartedAt.Value).ToString(@"hh\:mm\:ss")
                        : null,
                    Activities = subTaskActivities
                });
            }

            return new TaskDto
            {
                Id = task.Id,
                TaskName = task.TaskName,
                Department = task.Department,
                AssignedToIds = task.TaskAssignees
                    .Select(x => x.EmployeeId)
                    .ToList(),

                AssignedToNames = task.TaskAssignees
                    .Select(x => $"{x.Employee.FirstName} {x.Employee.LastName}")
                    .ToList(),

                AssignedById = task.AssignedById,
        
                AssignedByName = assignedByName,

                Deadline = task.Deadline,
                Priority = task.Priority,
                Description = task.Description,
                Status = task.Status,

                CreatedAt = task.CreatedAt,
                StartedAt = task.StartedAt,
                CompletedAt = task.CompletedAt,

                WorkedTime =
                    task.StartedAt.HasValue &&
                    task.CompletedAt.HasValue
                        ? (task.CompletedAt.Value - task.StartedAt.Value)
                            .ToString(@"hh\:mm\:ss")
        : null,

                Attachments = task.Attachments
                    .Select(x => new TaskAttachmentDto
                    {
                        Id = x.Id,
                        FileName = x.FileName,
                        FilePath = x.FilePath
                    })
                          .ToList(),
                SubTasks = subTasks,
                Activities = activities
            };
        }
    }
}