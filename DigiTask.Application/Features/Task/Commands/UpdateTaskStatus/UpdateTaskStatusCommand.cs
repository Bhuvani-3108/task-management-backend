
using DigiTask.Application.Interfaces;
using DigiTask.Application.Common.Validation;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace DigiTask.Application.Features.Tasks.Commands.UpdateTaskStatus
{
    public class UpdateTaskStatusCommand : IRequest<bool>
    {

        public int TaskId { get; set; }

        public TaskStatusType Status { get; set; }
    }

    public class UpdateTaskStatusCommandHandler
        : IRequestHandler<UpdateTaskStatusCommand, bool>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly INotificationService _notificationService;
   
        private readonly ICurrentUserService _currentUserService;
        private readonly IUserDisplayService _userDisplayService;

        public UpdateTaskStatusCommandHandler(
      ITaskRepository taskRepository,
      IDateTimeProvider dateTimeProvider,
      INotificationService notificationService,
      ICurrentUserService currentUserService,
      IUserDisplayService userDisplayService)
      
        {
            _taskRepository = taskRepository;
            _dateTimeProvider = dateTimeProvider;
            _notificationService = notificationService;
            _currentUserService = currentUserService;
            _userDisplayService = userDisplayService;
         
        }

        public async Task<bool> Handle(
            UpdateTaskStatusCommand request,
            CancellationToken cancellationToken)
        {
            var task = await _taskRepository.GetByIdAsync(request.TaskId);

            var currentEmployeeId = _currentUserService.UserId;

            var updatedByName =
                await _userDisplayService.GetUserDisplayName(
                    _currentUserService.UserId,
                    _currentUserService.Role);


            if (task is null)
            {
                throw new KeyNotFoundException("Task not found.");

            }
            TaskValidation.ValidateEditPermission(task, _currentUserService.UserId, _currentUserService.Role);
            var oldStatus = task.Status;

            if (request.Status == TaskStatusType.InProgress && task.StartedAt == null)
            {
                task.StartedAt = _dateTimeProvider.Now;
            }

            if (request.Status == TaskStatusType.Done)
            {
                task.CompletedAt = _dateTimeProvider.Now;

                if (task.StartedAt != null)
                {
                    task.WorkedHours =
                        (task.CompletedAt - task.StartedAt)?.TotalHours;
                }
            }

            task.Status = request.Status;

            if (oldStatus != request.Status)
            {
                task.Activities.Add(new TaskActivityEntity
                {
                    ActivityType = TaskActivityType.StatusChanged,
                    ChangedById = _currentUserService.UserId,
                    ChangedByRole = _currentUserService.Role,
                    OldValue = oldStatus.ToString(),
                    NewValue = request.Status.ToString(),
                    CreatedAt = _dateTimeProvider.Now
                });

                int notifyUserId;
                RoleType notifyRole;

                if (currentEmployeeId == task.AssignedToId)
                {
                    notifyUserId = task.AssignedById;
                    notifyRole = task.AssignedByRole;
                }
                else
                {
                    notifyUserId = task.AssignedToId;
                    notifyRole = RoleType.Employee;
                }

                await _notificationService.SendNotificationAsync(
                   notifyUserId,
                   notifyRole,
                   "Task Status Changed",
                   $"Task '{task.TaskName}' status changed from {oldStatus} to {task.Status} by {updatedByName}.",
                   NotificationType.TaskStatusChanged,
                   task.Id);
            }

            await _taskRepository.UpdateAsync(task);

            return true;
        }
    }
}
