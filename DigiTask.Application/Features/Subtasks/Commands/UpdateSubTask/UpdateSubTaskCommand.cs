
﻿using DigiTask.Application.Common.Helpers;
using DigiTask.Application.Common.Validation;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Configuration;

namespace DigiTask.Application.Features.SubTasks.Commands.UpdateSubTask
{
    public class UpdateSubTaskCommand : IRequest<SubTaskDto>
    {
        public int Id { get; set; }

        public string? SubTaskName { get; set; }

        public int? AssignedToId { get; set; }

        public DateTime? Deadline { get; set; }

        public bool? DeadlineHasTime { get; set; }

        public PriorityType? Priority { get; set; }

        public string? Description { get; set; }

        public TaskStatusType? Status { get; set; }

        [BindNever]
        public int UpdatedById { get; set; }

        [BindNever]
        public RoleType UpdatedByRole { get; set; }
    }

    public class UpdateSubTaskCommandHandler
        : IRequestHandler<UpdateSubTaskCommand, SubTaskDto>
    {
        private readonly ISubTaskRepository _subTaskRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly INotificationService _notificationService;
        private readonly ITaskRepository _taskRepository;
        private readonly IUserDisplayService _userDisplayService;
        private readonly IEmailService _emailService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IConfiguration _configuration;

        public UpdateSubTaskCommandHandler(
            ISubTaskRepository subTaskRepository,
            IEmployeeRepository employeeRepository,
            ITaskRepository taskRepository,
            IDateTimeProvider dateTimeProvider,
            INotificationService notificationService,
            IUserDisplayService userDisplayService,
            IEmailService emailService,
            ICurrentUserService currentUserService,
            IConfiguration configuration)
        {
            _subTaskRepository = subTaskRepository;
            _employeeRepository = employeeRepository;
            _dateTimeProvider = dateTimeProvider;
            _taskRepository = taskRepository;
            _notificationService = notificationService;
            _userDisplayService = userDisplayService;
            _emailService = emailService;
            _currentUserService = currentUserService;
            _configuration = configuration;
        }

        public async Task<SubTaskDto> Handle(
            UpdateSubTaskCommand request,
            CancellationToken cancellationToken)
        {
            var subTask =
                await _subTaskRepository.GetByIdAsync(request.Id);

            if (subTask == null)
                throw new KeyNotFoundException("SubTask not found.");

            SubTaskValidation.Validate(
                request,
                subTask);

            var task =
           await _taskRepository.GetByIdAsync(subTask.TaskId);

            if (task == null)
                throw new KeyNotFoundException("Task not found.");
             
            SubTaskValidation.ValidateEditPermission(
                subTask,
                task,
                _currentUserService.UserId,
                _currentUserService.Role);

            // Identity is populated by the controller from the authenticated
            // request; never trust a client-supplied actor for authorization or
            // activity attribution.
            request.UpdatedById = _currentUserService.UserId;
            request.UpdatedByRole = _currentUserService.Role;
            var currentUserId = request.UpdatedById;

            var updatedByName =
                await _userDisplayService.GetUserDisplayName(
                    request.UpdatedById,
                    request.UpdatedByRole);

            var oldStatus = subTask.Status;

            if (!string.IsNullOrWhiteSpace(request.SubTaskName) &&
                request.SubTaskName.Trim() != subTask.SubTaskName)
            {
                subTask.Activities.Add(new SubTaskActivityEntity
                {
                    SubTaskId = subTask.Id,
                    ActivityType = SubTaskActivityType.SubTaskNameChanged,
                    ChangedById = currentUserId,
                    ChangedByRole = request.UpdatedByRole,
                    OldValue = subTask.SubTaskName,
                    NewValue = request.SubTaskName.Trim(),
                    CreatedAt = _dateTimeProvider.Now
                });

                subTask.SubTaskName = request.SubTaskName.Trim();
            }


            if (!string.IsNullOrWhiteSpace(request.Description) &&
                request.Description.Trim() != subTask.Description)
            {
                subTask.Activities.Add(new SubTaskActivityEntity
                {
                    SubTaskId = subTask.Id,
                    ActivityType = SubTaskActivityType.DescriptionChanged,
                    ChangedById = currentUserId,
                    ChangedByRole = request.UpdatedByRole,
                    OldValue = subTask.Description ?? "",
                    NewValue = request.Description.Trim(),
                    CreatedAt = _dateTimeProvider.Now
                });

                subTask.Description = request.Description.Trim();
            }

            if (request.Priority.HasValue &&
                request.Priority.Value != subTask.Priority)
            {
                subTask.Activities.Add(new SubTaskActivityEntity
                {
                    SubTaskId = subTask.Id,
                    ActivityType = SubTaskActivityType.PriorityChanged,
                    ChangedById = currentUserId,
                    ChangedByRole = request.UpdatedByRole,
                    OldValue = subTask.Priority.ToString(),
                    NewValue = request.Priority.Value.ToString(),
                    CreatedAt = _dateTimeProvider.Now
                });

                subTask.Priority = request.Priority.Value;
            }

            if (request.Deadline.HasValue)
            {
                var updatedDeadlineHasTime = request.DeadlineHasTime ?? subTask.DeadlineHasTime;
                var updatedDeadline = TaskValidation.NormalizeDeadline(
                    request.Deadline.Value,
                    updatedDeadlineHasTime);
                var deadlineChanged = updatedDeadline != subTask.Deadline;
                var deadlineTimeModeChanged = updatedDeadlineHasTime != subTask.DeadlineHasTime;

                if (deadlineChanged || deadlineTimeModeChanged)
                {
                    subTask.Activities.Add(new SubTaskActivityEntity
                    {
                        SubTaskId = subTask.Id,
                        ActivityType = SubTaskActivityType.DeadlineChanged,
                        ChangedById = currentUserId,
                        ChangedByRole = request.UpdatedByRole,
                        OldValue = subTask.Deadline.ToString(
                            subTask.DeadlineHasTime ? "dd-MM-yyyy HH:mm" : "dd-MM-yyyy"),
                        NewValue = updatedDeadline.ToString(
                            updatedDeadlineHasTime ? "dd-MM-yyyy HH:mm" : "dd-MM-yyyy"),
                        CreatedAt = _dateTimeProvider.Now
                    });

                    subTask.Deadline = updatedDeadline;
                    subTask.DeadlineHasTime = updatedDeadlineHasTime;
                }
            }


            if (request.AssignedToId.HasValue &&
                request.AssignedToId.Value != subTask.AssignedToId)
            {
                var oldEmployee =
                    await _employeeRepository.GetByIdAsync(subTask.AssignedToId);

                var newEmployee =
                    await _employeeRepository.GetByIdAsync(request.AssignedToId.Value);

                if (newEmployee == null)
                    throw new KeyNotFoundException("Employee not found.");

                if (!newEmployee.IsActive)
                    throw new ArgumentException(
                        "Cannot assign subtask to an inactive employee.");

                if (newEmployee.Department != task.Department)
                {
                    throw new ArgumentException(
                        "Selected employee does not belong to the task department.");
                }


                subTask.Activities.Add(new SubTaskActivityEntity
                {
                    SubTaskId = subTask.Id,
                    ActivityType = SubTaskActivityType.Unassigned,
                    ChangedById = currentUserId,
                    ChangedByRole = request.UpdatedByRole,
                    OldValue = $"{oldEmployee?.FirstName} {oldEmployee?.LastName}",
                    CreatedAt = _dateTimeProvider.Now
                });

                subTask.AssignedToId = request.AssignedToId.Value;

                subTask.Activities.Add(new SubTaskActivityEntity
                {
                    SubTaskId = subTask.Id,
                    ActivityType = SubTaskActivityType.Assigned,
                    ChangedById = currentUserId,
                    ChangedByRole = request.UpdatedByRole,
                    NewValue = $"{newEmployee.FirstName} {newEmployee.LastName}",
                    CreatedAt = _dateTimeProvider.Now
                });

                await _notificationService.SendNotificationAsync(
                    newEmployee.Id,
                    newEmployee.Role,
                    "New Sub Task Assigned",
                    $"New sub task '{subTask.SubTaskName}' assigned by {updatedByName}.",
                    NotificationType.SubTaskAssigned,
                    subTask.Id);

            }

            if (request.Status.HasValue &&
                request.Status.Value != subTask.Status)
            {
                subTask.Activities.Add(new SubTaskActivityEntity
                {
                    SubTaskId = subTask.Id,
                    ActivityType = SubTaskActivityType.StatusChanged,
                    ChangedById = currentUserId,
                    ChangedByRole = request.UpdatedByRole,
                    OldValue = oldStatus.ToString(),
                    NewValue = request.Status.Value.ToString(),
                    CreatedAt = _dateTimeProvider.Now
                });

                TaskMetricsHelper.ApplyStatusTransition(subTask, request.Status.Value, _dateTimeProvider.Now);
                    int notifyEmployeeId;
                    RoleType notifyRole;

                bool isAssignee =
                     !request.UpdatedByRole.IsAdministrator() &&
                     currentUserId == subTask.AssignedToId;

                if (isAssignee)
                {
                    // Assignee updated -> notify Admin
                    notifyEmployeeId = subTask.AssignedById;
                    notifyRole = subTask.AssignedByRole;
                }
                else
                {
                    // Admin/other updater -> notify assignee
                    var employee = await _employeeRepository.GetByIdAsync(subTask.AssignedToId);

                    if (employee == null)
                        throw new KeyNotFoundException("Assigned employee not found.");

                    notifyEmployeeId = employee.Id;
                    notifyRole = employee.Role;
                }

                await _notificationService.SendNotificationAsync(
                    notifyEmployeeId,
                    notifyRole,
                    "Sub Task Status Changed",
                    $"Sub Task '{subTask.SubTaskName}' status changed from {oldStatus} to {request.Status.Value} by {updatedByName}.",
                    NotificationType.SubTaskStatusChanged,
                    subTask.Id);

                var receiverEmail = await _userDisplayService.GetUserEmail(
                    notifyEmployeeId,
                    notifyRole);

                if (!string.IsNullOrEmpty(receiverEmail))
                {
                    var taskUrl = ClientAppUrlHelper.GetTaskUrl(_configuration, task.Id);

                    await _emailService.SendStatusUpdatedEmailAsync(
                        receiverEmail,
                        updatedByName,
                        subTask.SubTaskName,
                        oldStatus.ToString(),
                        request.Status.Value.ToString(),
                        taskUrl,
                        "updated the subtask status.");
                }

            }
            
            await _subTaskRepository.UpdateAsync(subTask);

            // Keep parent task worked hours synchronized
            task.WorkedHours = Math.Round(TaskMetricsHelper.CalculateTotalWorkingHours(task, _dateTimeProvider.Now), 2);
            await _taskRepository.UpdateAsync(task);

            var assignedEmployee =
                await _employeeRepository.GetByIdAsync(subTask.AssignedToId);

            return new SubTaskDto
            {
                Id = subTask.Id,
                TaskId = subTask.TaskId,
                SubTaskName = subTask.SubTaskName,
                AssignedToId = subTask.AssignedToId,
                AssignedToName = assignedEmployee != null
                    ? $"{assignedEmployee.FirstName} {assignedEmployee.LastName}"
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
                WorkedTime = TaskMetricsHelper.GetWorkingHours(subTask, _dateTimeProvider.Now),
                WorkingHours = TaskMetricsHelper.GetWorkingHours(subTask, _dateTimeProvider.Now)
            };
        }
    }
}
