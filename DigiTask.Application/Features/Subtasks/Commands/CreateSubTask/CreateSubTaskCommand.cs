
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.SubTasks.Commands.CreateSubTask
{
    public class CreateSubTaskCommand : IRequest<SubTaskDto>
    {
        public int TaskId { get; set; }

        public string SubTaskName { get; set; } = string.Empty;

        public int AssignedToId { get; set; }

        public DateTime Deadline { get; set; }

        public PriorityType Priority { get; set; }

        public TaskStatusType Status { get; set; }

        public string Description { get; set; } = string.Empty;
    }

    public class CreateSubTaskCommandHandler
        : IRequestHandler<CreateSubTaskCommand, SubTaskDto>
    {
        private readonly ISubTaskRepository _subTaskRepository;
        private readonly ITaskRepository _taskRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly INotificationService _notificationService;

        public CreateSubTaskCommandHandler(
            ISubTaskRepository subTaskRepository,
            ITaskRepository taskRepository,
            IEmployeeRepository employeeRepository,
            IDateTimeProvider dateTimeProvider,
            INotificationService notificationService)
        {
            _subTaskRepository = subTaskRepository;
            _taskRepository = taskRepository;
            _employeeRepository = employeeRepository;
            _dateTimeProvider = dateTimeProvider;
            _notificationService = notificationService;
        }

        public async Task<SubTaskDto> Handle(
            CreateSubTaskCommand request,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.SubTaskName))
                throw new ArgumentException("Sub Task Name is required.");

            if (string.IsNullOrWhiteSpace(request.Description))
                throw new ArgumentException("Description is required.");

            if (request.AssignedToId <= 0)
                throw new ArgumentException("Assigned employee is required.");

            if (request.Deadline <= _dateTimeProvider.Now)
                throw new ArgumentException("Deadline must be future date.");

            var task =
                await _taskRepository.GetByIdAsync(request.TaskId);

            if (task is null)
                throw new KeyNotFoundException("Task not found.");

            var employee =
                await _employeeRepository.GetByIdAsync(request.AssignedToId);

            if (employee is null)
                throw new KeyNotFoundException("Assigned employee not found.");

            var subTask = new SubTaskEntity
            {
                TaskId = request.TaskId,
                SubTaskName = request.SubTaskName.Trim(),
                AssignedToId = request.AssignedToId,
                Deadline = request.Deadline,
                Priority = request.Priority,
                Description = request.Description.Trim(),
                Status = TaskStatusType.ToDo,
                CreatedAt = _dateTimeProvider.Now,

                AssignedById = task.AssignedById
            };

            var createdSubTask =
                await _subTaskRepository.CreateAsync(subTask);

            await _notificationService.SendNotificationAsync(
                createdSubTask.AssignedToId,
                $"New SubTask assigned: {createdSubTask.SubTaskName} in Task '{task.TaskName}'"
            );

            return new SubTaskDto
            {
                Id = createdSubTask.Id,
                TaskId = createdSubTask.TaskId,
                SubTaskName = createdSubTask.SubTaskName,

                AssignedToId = createdSubTask.AssignedToId,
                AssignedToName =
                    $"{employee.FirstName} {employee.LastName}",

                Deadline = createdSubTask.Deadline,
                Priority = createdSubTask.Priority,
                Description = createdSubTask.Description,
                Status = createdSubTask.Status
            };
        }
    }
}