
using DigiTask.Application.Interfaces;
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
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IEmployeeRepository _employeeRepository;

        public UpdateTaskStatusCommandHandler(
      ITaskRepository taskRepository,
      IDateTimeProvider dateTimeProvider,
      INotificationService notificationService,
      IHttpContextAccessor httpContextAccessor,
      IEmployeeRepository employeeRepository)
        {
            _taskRepository = taskRepository;
            _dateTimeProvider = dateTimeProvider;
            _notificationService = notificationService;
            _httpContextAccessor = httpContextAccessor;
            _employeeRepository = employeeRepository;
        }

        public async Task<bool> Handle(
            UpdateTaskStatusCommand request,
            CancellationToken cancellationToken)
        {
            var task = await _taskRepository.GetByIdAsync(request.TaskId);
            var employeeIdClaim = _httpContextAccessor
    .HttpContext?
    .User?
    .FindFirst("EmployeeId")?.Value;

            if (string.IsNullOrEmpty(employeeIdClaim))
                throw new UnauthorizedAccessException();

            var currentEmployeeId = int.Parse(employeeIdClaim);

            var updatedBy =
                await _employeeRepository.GetByIdAsync(currentEmployeeId);

            if (updatedBy == null)
                throw new KeyNotFoundException("Employee not found.");


            if (task is null)
            {
                throw new KeyNotFoundException("Task not found.");

            }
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
                int notifyEmployeeId;

                if (currentEmployeeId == task.AssignedToId)
                {
                    // Employee updated -> notify TL
                    notifyEmployeeId = task.AssignedById;
                }
                else
                {
                    // TL updated -> notify Employee
                    notifyEmployeeId = task.AssignedToId;
                }

                await _notificationService.SendNotificationAsync(
                    notifyEmployeeId,
                    $"Task '{task.TaskName}' status changed to {request.Status} by {updatedBy.FirstName}");
            }

            await _taskRepository.UpdateAsync(task);

            return true;
        }
    }
}