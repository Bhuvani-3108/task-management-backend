
﻿using DigiTask.Application.Common.Helpers;
using DigiTask.Application.Common.Validation;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Configuration;

namespace DigiTask.Application.Features.SubTasks.Commands.CreateSubTask
{
    public class CreateSubTaskCommand : IRequest<SubTaskDto>
    {
        public int TaskId { get; set; }

        public string SubTaskName { get; set; } = string.Empty;

        public int AssignedToId { get; set; }

        [BindNever]
        public int AssignedById { get; set; }

        [BindNever]
        public RoleType AssignedByRole { get; set; }

        public DateTime Deadline { get; set; }

        public bool DeadlineHasTime { get; set; } = true;

        public PriorityType Priority { get; set; }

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
        private readonly IUserDisplayService _userDisplayService;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;


        public CreateSubTaskCommandHandler(
            ISubTaskRepository subTaskRepository,
            ITaskRepository taskRepository,
            IEmployeeRepository employeeRepository,
            IDateTimeProvider dateTimeProvider,
            INotificationService notificationService,
            IUserDisplayService userDisplayService,
            IEmailService emailService,
            IConfiguration configuration)
        {
            _subTaskRepository = subTaskRepository;
            _taskRepository = taskRepository;
            _employeeRepository = employeeRepository;
            _dateTimeProvider = dateTimeProvider;
            _notificationService = notificationService;
            _userDisplayService = userDisplayService;
            _emailService = emailService;
            _configuration = configuration;
        }

        public async Task<SubTaskDto> Handle(
            CreateSubTaskCommand request,
            CancellationToken cancellationToken)
        {
            request.Deadline = TaskValidation.NormalizeDeadline(
                request.Deadline,
                request.DeadlineHasTime);
            SubTaskValidation.Validate(request, _dateTimeProvider);

            var task =
                await _taskRepository.GetByIdAsync(request.TaskId);

            if (task is null)
                throw new KeyNotFoundException("Task not found.");

            SubTaskValidation.ValidateCreatePermission(
                task,
                request.AssignedToId,
                request.AssignedById,
                request.AssignedByRole);
            
            var employee =
                await _employeeRepository.GetByIdAsync(request.AssignedToId);

            if (employee is null)
                throw new KeyNotFoundException("Assigned employee not found.");

            if (!employee.IsActive)
                throw new ArgumentException("Cannot assign subtask to an inactive employee.");

            if (employee.Department != task.Department)
            {
                throw new ArgumentException(
                    "Selected employee does not belong to the task department.");
            }
            var assignedByName =
                await _userDisplayService.GetUserDisplayName(
                    request.AssignedById,
                    request.AssignedByRole);

            var subTask = new SubTaskEntity
            {
                TaskId = request.TaskId,
                SubTaskName = request.SubTaskName.Trim(),
                AssignedToId = request.AssignedToId,
                Deadline = request.Deadline,
                DeadlineHasTime = request.DeadlineHasTime,
                Priority = request.Priority,
                Description = request.Description.Trim(),
                Status = TaskStatusType.ToDo,
                CreatedAt = _dateTimeProvider.Now,
                AssignedById = request.AssignedById,
                AssignedByRole = request.AssignedByRole,
            };

            task.Activities.Add(new TaskActivityEntity
            {
                TaskId = task.Id,
                ActivityType = TaskActivityType.SubTaskCreated,
                ChangedById = request.AssignedById,
                ChangedByRole = request.AssignedByRole,
                OldValue = string.Empty,
                // The entity is persisted below; use the value already available
                // on the new entity when recording the activity.
                NewValue = subTask.SubTaskName,
                CreatedAt = _dateTimeProvider.Now
            });

            subTask.Activities.Add(new SubTaskActivityEntity
            {
                ActivityType = SubTaskActivityType.Assigned,
                ChangedById = request.AssignedById,
                ChangedByRole = request.AssignedByRole,
                AssignedToId = subTask.AssignedToId,
                CreatedAt = _dateTimeProvider.Now
            });

            subTask.Activities.Add(new SubTaskActivityEntity
            {
                ActivityType = SubTaskActivityType.SubTaskCreated,
                ChangedById = request.AssignedById,
                ChangedByRole = request.AssignedByRole,
                OldValue = string.Empty,
                NewValue = subTask.SubTaskName,
                CreatedAt = _dateTimeProvider.Now
            });

            var createdSubTask =
                await _subTaskRepository.CreateAsync(subTask);

            await _notificationService.SendNotificationAsync(
                employee.Id,
                employee.Role,
                "New Sub Task Assigned",
                $"New sub task '{createdSubTask.SubTaskName}' assigned by {assignedByName}.",
                NotificationType.SubTaskAssigned,
                createdSubTask.Id);

            var taskUrl = ClientAppUrlHelper.GetTaskUrl(_configuration, createdSubTask.TaskId);


            await _emailService.SendTaskAssignedEmailAsync(
                employee.Email,
                assignedByName,
                createdSubTask.SubTaskName,
                createdSubTask.Priority.ToString(),
                createdSubTask.Deadline,
                taskUrl,
                "assigned a Subtask to you.");

            return new SubTaskDto
            {
                Id = createdSubTask.Id,
                TaskId = createdSubTask.TaskId,
                SubTaskName = createdSubTask.SubTaskName,
                AssignedToId = createdSubTask.AssignedToId,
                AssignedToName = $"{employee.FirstName} {employee.LastName}",
                Deadline = createdSubTask.Deadline,
                DeadlineHasTime = createdSubTask.DeadlineHasTime,
                Priority = createdSubTask.Priority,
                Description = createdSubTask.Description,
                Status = createdSubTask.Status,
                CreatedAt = createdSubTask.CreatedAt,
                StartedAt = createdSubTask.StartedAt,
                CompletedAt = createdSubTask.CompletedAt,
                WorkedTime = "0 mins",
                WorkingHours = "0 mins"
            };
        }
    }
}
