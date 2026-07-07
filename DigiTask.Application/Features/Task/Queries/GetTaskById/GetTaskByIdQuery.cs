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
            var task = await _taskRepository.GetByIdAsync(request.Id);

            if (task is null)
            {
                throw new KeyNotFoundException("Task not found.");
            }


            var assignedByName =
                await _userDisplayService.GetUserDisplayName(
                    task.AssignedById,
                    task.AssignedByRole);
            return new TaskDto
            {
                Id = task.Id,
                TaskName = task.TaskName,
                Department = task.Department,

                AssignedToId = task.AssignedToId,
                AssignedToName =
        task.AssignedTo.FirstName + " " +
        task.AssignedTo.LastName,

                AssignedById = task.AssignedById,
                //        AssignedByName =
                //task.AssignedBy.FirstName + " " +
                //task.AssignedBy.LastName,
                AssignedByName = assignedByName,

                Deadline = task.Deadline,
                Priority = task.Priority,
                Description = task.Description,
                Status = task.Status,

                CreatedAt = task.CreatedAt,
                StartedAt = task.StartedAt,
                CompletedAt = task.CompletedAt,

        //        WorkedHours = task.WorkedHours.HasValue
        //? Math.Round(task.WorkedHours.Value, 2)
        //: null,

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
        .ToList()
            };
        }
    }
}