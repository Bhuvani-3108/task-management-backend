
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace DigiTask.Application.Features.SubTasks.Commands.UpdateSubTask
{
    public class UpdateSubTaskCommand : IRequest<SubTaskDto>
    {
        public int Id { get; set; }

        public string? SubTaskName { get; set; }

        public int? AssignedToId { get; set; }

        public DateTime? Deadline { get; set; }

        public PriorityType? Priority { get; set; }

        public string? Description { get; set; }

        public TaskStatusType? Status { get; set; }
    }

    public class UpdateSubTaskCommandHandler
        : IRequestHandler<UpdateSubTaskCommand, SubTaskDto>
    {
        private readonly ISubTaskRepository _subTaskRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly INotificationService _notificationService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UpdateSubTaskCommandHandler(
            ISubTaskRepository subTaskRepository,
            IEmployeeRepository employeeRepository,
            IDateTimeProvider dateTimeProvider,
            INotificationService notificationService,
            IHttpContextAccessor httpContextAccessor)
        {
            _subTaskRepository = subTaskRepository;
            _employeeRepository = employeeRepository;
            _dateTimeProvider = dateTimeProvider;
            _notificationService = notificationService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<SubTaskDto> Handle(
            UpdateSubTaskCommand request,
            CancellationToken cancellationToken)
        {
            var subTask =
                await _subTaskRepository.GetByIdAsync(request.Id);

            if (subTask is null)
                throw new KeyNotFoundException("Sub task not found.");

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

            var oldStatus = subTask.Status;


            if (!string.IsNullOrWhiteSpace(request.SubTaskName))
                subTask.SubTaskName = request.SubTaskName.Trim();

            if (!string.IsNullOrWhiteSpace(request.Description))
                subTask.Description = request.Description.Trim();

            if (request.Priority.HasValue)
                subTask.Priority = request.Priority.Value;

            if (request.Deadline.HasValue)
            {
                if (request.Deadline <= _dateTimeProvider.Now)
                    throw new ArgumentException("Invalid deadline.");

                subTask.Deadline = request.Deadline.Value;
            }

            if (request.AssignedToId.HasValue)
            {
                var employee =
                    await _employeeRepository.GetByIdAsync(request.AssignedToId.Value);

                if (employee is null)
                    throw new KeyNotFoundException("Employee not found.");

                subTask.AssignedToId = request.AssignedToId.Value;
            }


            if (request.Status.HasValue)
            {
                subTask.Status = request.Status.Value;

                if (request.Status == TaskStatusType.InProgress &&
                    subTask.StartedAt == null)
                {
                    subTask.StartedAt = _dateTimeProvider.Now;
                }

                if (request.Status == TaskStatusType.Completed ||
                    request.Status == TaskStatusType.Done)
                {
                    subTask.CompletedAt = _dateTimeProvider.Now;

                    if (subTask.StartedAt.HasValue)
                    {
                        subTask.WorkedHours =
                            (subTask.CompletedAt.Value -
                             subTask.StartedAt.Value)
                            .TotalHours;
                    }
                }

                if (oldStatus != request.Status.Value)
                {
                    int notifyEmployeeId;

                    if (currentEmployeeId == subTask.AssignedToId)
                    {
                        // Employee updated → notify TL
                        notifyEmployeeId = subTask.AssignedById;
                    }
                    else
                    {
                        // TL updated → notify Employee
                        notifyEmployeeId = subTask.AssignedToId;
                    }

                    await _notificationService.SendNotificationAsync(
                        notifyEmployeeId,
                        $"SubTask '{subTask.SubTaskName}' status changed to {subTask.Status} by {updatedBy.FirstName}");
                }
            }

            await _subTaskRepository.UpdateAsync(subTask);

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
                Priority = subTask.Priority,
                Description = subTask.Description,
                Status = subTask.Status,

                CreatedAt = subTask.CreatedAt,
                StartedAt = subTask.StartedAt,
                CompletedAt = subTask.CompletedAt,
                WorkedHours = subTask.WorkedHours
            };
        }
    }
}