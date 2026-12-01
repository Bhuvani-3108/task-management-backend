
using DigiTask.Application.Common.Helpers;
using DigiTask.Application.Common.Validation;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Text.Json.Serialization;

namespace DigiTask.Application.Features.Tasks.Commands.UpdateTask
{
    public class UpdateTaskCommand : IRequest<TaskDto>
    {
        [JsonIgnore]
        public int Id { get; set; }

        public string? TaskName { get; set; }

        public int? Department { get; set; }

        public List<int>? AssignedToIds { get; set; }

        public DateTime? Deadline { get; set; }

        public bool? DeadlineHasTime { get; set; }

        public PriorityType? Priority { get; set; }

        public string? Description { get; set; }

        public TaskStatusType? Status { get; set; }

        public List<IFormFile>? Images { get; set; }
        [JsonIgnore]
        public int UpdatedById { get; set; }

        [JsonIgnore]
        public RoleType UpdatedByRole { get; set; }
    }

    public class UpdateTaskCommandHandler
        : IRequestHandler<UpdateTaskCommand, TaskDto>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly IFileService _fileService;
        private readonly INotificationService _notificationService;
        private readonly IUserDisplayService _userDisplayService;
        private readonly IEmailService _emailService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IConfiguration _configuration;

        public UpdateTaskCommandHandler(
            ITaskRepository taskRepository,
            IEmployeeRepository employeeRepository,
            IDateTimeProvider dateTimeProvider,
            INotificationService notificationService,
            IUserDisplayService userDisplayService,
            IFileService fileService,
            ICurrentUserService currentUserService,
            IEmailService emailService,
            IConfiguration configuration)
        {
            _taskRepository = taskRepository;
            _employeeRepository = employeeRepository;
            _dateTimeProvider = dateTimeProvider;
            _fileService = fileService;
            _notificationService = notificationService;
            _userDisplayService = userDisplayService;
            _emailService = emailService;
            _currentUserService = currentUserService;
            _configuration = configuration;

        }
        public async Task<TaskDto> Handle(
            UpdateTaskCommand request,
            CancellationToken cancellationToken)
        {
            if (request.Deadline.HasValue && request.DeadlineHasTime == false)
            {
                request.Deadline = TaskValidation.NormalizeDeadline(
                    request.Deadline.Value,
                    hasTime: false);
            }

            var task = await _taskRepository.GetByIdWithAssigneesAsync(request.Id);

            TaskValidation.Validate(
                request,
                task);

            TaskValidation.ValidateEditPermission(
                task,
                _currentUserService.UserId,
                _currentUserService.Role);


            TaskValidation.ValidateImages(request.Images);

            var updatedByName =
                await _userDisplayService.GetUserDisplayName(
                    request.UpdatedById,
                    request.UpdatedByRole);

            var assignmentEmailRecipients = new List<EmployeeEntity>();

            if (!string.IsNullOrWhiteSpace(request.TaskName) &&
                task.TaskName != request.TaskName.Trim())
            {
                task.Activities.Add(new TaskActivityEntity
                {
                    ActivityType = TaskActivityType.TaskNameChanged,
                    ChangedById = request.UpdatedById,
                    ChangedByRole = request.UpdatedByRole,
                    OldValue = task.TaskName,
                    NewValue = request.TaskName.Trim(),
                    CreatedAt = _dateTimeProvider.Now
                });

                task.TaskName = request.TaskName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(request.Description))
                task.Description = request.Description.Trim();

            if (request.Priority.HasValue &&
                task.Priority != request.Priority.Value)
            {
                task.Activities.Add(new TaskActivityEntity
                {
                    ActivityType = TaskActivityType.PriorityChanged,
                    ChangedById = request.UpdatedById,
                    ChangedByRole = request.UpdatedByRole,
                    OldValue = task.Priority.ToString(),
                    NewValue = request.Priority.Value.ToString(),
                    CreatedAt = _dateTimeProvider.Now
                });

                task.Priority = request.Priority.Value;
            }
            if (request.Deadline.HasValue)
            {
                var updatedDeadlineHasTime = request.DeadlineHasTime ?? task.DeadlineHasTime;
                var deadlineChanged = task.Deadline != request.Deadline.Value;
                var deadlineTimeModeChanged = task.DeadlineHasTime != updatedDeadlineHasTime;

                if (deadlineChanged || deadlineTimeModeChanged)
                {
                    task.Activities.Add(new TaskActivityEntity
                    {
                        ActivityType = TaskActivityType.DeadlineChanged,
                        ChangedById = request.UpdatedById,
                        ChangedByRole = request.UpdatedByRole,
                        OldValue = task.Deadline.ToString("dd MMM yyyy hh:mm tt"),
                        NewValue = request.Deadline.Value.ToString("dd MMM yyyy hh:mm tt"),
                        CreatedAt = _dateTimeProvider.Now
                    });

                    task.Deadline = request.Deadline.Value;
                    task.DeadlineHasTime = updatedDeadlineHasTime;
                }
            }


            if (request.Department.HasValue &&
                task.Department != request.Department.Value)
            {
                task.Activities.Add(new TaskActivityEntity
                {
                    ActivityType = TaskActivityType.DepartmentChanged,
                    ChangedById = request.UpdatedById,
                    ChangedByRole = request.UpdatedByRole,
                    OldValue = task.Department.ToString(),
                    NewValue = request.Department.Value.ToString(),
                    CreatedAt = _dateTimeProvider.Now
                });

                task.Department = request.Department.Value;
            }


            if (request.AssignedToIds != null && request.AssignedToIds.Any())
            {
                var requestedEmployees = new Dictionary<int, EmployeeEntity>();
                var oldAssignees = task.TaskAssignees
                .Select(x => x.EmployeeId)
                .ToList();

                var removedAssignees = oldAssignees
                 .Except(request.AssignedToIds)
                 .ToList();

                var addedAssignees = request.AssignedToIds
                    .Except(oldAssignees)
                    .ToList();

                var employees = await _employeeRepository.GetByIdsAsync(request.AssignedToIds);
                var employeesById = employees.ToDictionary(employee => employee.Id);

                foreach (var employeeId in request.AssignedToIds)
                {
                    if (!employeesById.TryGetValue(employeeId, out var employee))
                        throw new KeyNotFoundException("Employee not found.");

                    if (!employee.IsActive)
                        throw new ArgumentException("Cannot assign task to an inactive employee.");

                    var departmentToCheck = request.Department ?? task.Department;

                    if (employee.Department != departmentToCheck)
                        throw new ArgumentException("Selected employee does not belong to the selected department.");

                    requestedEmployees[employeeId] = employee;
                }

                foreach (var employeeId in removedAssignees)
                {
                    task.Activities.Add(new TaskActivityEntity
                    {
                        ActivityType = TaskActivityType.AssigneeRemoved,
                        ChangedById = request.UpdatedById,
                        ChangedByRole = request.UpdatedByRole,
                        AssignedToId = employeeId,
                        CreatedAt = _dateTimeProvider.Now
                    });
                }


                task.TaskAssignees.Clear();

                foreach (var employeeId in request.AssignedToIds)
                {
                    task.TaskAssignees.Add(new TaskAssignee
                    {
                        TaskId = task.Id,
                        EmployeeId = employeeId,
                        Employee = requestedEmployees[employeeId]
                    });

                    if (addedAssignees.Contains(employeeId))
                    {
                        task.Activities.Add(new TaskActivityEntity
                        {
                            ActivityType = TaskActivityType.TaskAssigned,
                            ChangedById = request.UpdatedById,
                            ChangedByRole = request.UpdatedByRole,
                            AssignedToId = employeeId,
                            CreatedAt = _dateTimeProvider.Now
                        });


                        var employee = requestedEmployees[employeeId];
                        await _notificationService.SendNotificationAsync(
                            employee.Id,
                            employee.Role,
                            "New Task Assigned",
                            $"New task '{task.TaskName}' assigned by {updatedByName}.",
                            NotificationType.TaskAssigned,
                            task.Id);

                        if (employee.Id != request.UpdatedById ||
                            employee.Role != request.UpdatedByRole)
                        {
                            assignmentEmailRecipients.Add(employee);
                        }
                    }
                }
            }


            var oldStatus = task.Status;

            if (request.Status.HasValue)
            {
                if (oldStatus != request.Status.Value)
                {
                    task.Activities.Add(new TaskActivityEntity
                    {
                        ActivityType = TaskActivityType.StatusChanged,
                        ChangedById = request.UpdatedById,
                        ChangedByRole = request.UpdatedByRole,
                        OldValue = oldStatus.ToString(),
                        NewValue = request.Status.Value.ToString(),
                        CreatedAt = _dateTimeProvider.Now
                    });

                    TaskMetricsHelper.ApplyStatusTransition(task, request.Status.Value, _dateTimeProvider.Now);

                    var statusEmailTasks = new List<Task>();
                    foreach (var assignee in task.TaskAssignees)
                    {
                        bool isSameUser =
                             (request.UpdatedByRole == RoleType.Employee ||
                              request.UpdatedByRole == RoleType.TeamLead) &&
                             assignee.EmployeeId == request.UpdatedById;

                        if (!isSameUser)
                        {
                            var employee = assignee.Employee;

                            if (employee != null)
                            {
                                await _notificationService.SendNotificationAsync(
                                    employee.Id,
                                    employee.Role,
                                    "Task Status Changed",
                                    $"Task '{task.TaskName}' status changed from {oldStatus} to {task.Status} by {updatedByName}.",
                                    NotificationType.TaskStatusChanged,
                                    task.Id);
                            }
                        }
                    }


                    if (task.AssignedById != request.UpdatedById ||
                        task.AssignedByRole != request.UpdatedByRole)
                    {
                        await _notificationService.SendNotificationAsync(
                            task.AssignedById,
                            task.AssignedByRole,
                            "Task Status Changed",
                            $"Task '{task.TaskName}' status changed from {oldStatus} to {task.Status} by {updatedByName}.",
                            NotificationType.TaskStatusChanged,
                            task.Id);

                        var email = await _userDisplayService.GetUserEmail(
                            task.AssignedById,
                            task.AssignedByRole);

                        if (!string.IsNullOrEmpty(email))
                        {
                            var taskUrl = ClientAppUrlHelper.GetTaskUrl(_configuration, task.Id);

                            statusEmailTasks.Add(_emailService.SendStatusUpdatedEmailAsync(
                                email,
                                updatedByName,
                                task.TaskName,
                                oldStatus.ToString(),
                                request.Status.Value.ToString(),
                                taskUrl,
                                "updated the task status."));
                        }
                    }

                    foreach (var assignee in task.TaskAssignees)
                    {
                        if (assignee.EmployeeId != request.UpdatedById)
                        {
                            var employee = assignee.Employee;

                            if (employee != null)
                            {
                                var taskUrl = ClientAppUrlHelper.GetTaskUrl(_configuration, task.Id);

                                statusEmailTasks.Add(_emailService.SendStatusUpdatedEmailAsync(
                                    employee.Email,
                                    updatedByName,
                                    task.TaskName,
                                    oldStatus.ToString(),
                                    request.Status.Value.ToString(),
                                    taskUrl,
                                    "updated the task status."));
                            }
                        }
                    }

                    await Task.WhenAll(statusEmailTasks);
                }

            }

            if (request.Images != null &&
                request.Images.Count > 0)
            {
                foreach (var file in request.Images)
                {
                    var filePath =
                        await _fileService.UploadFileAsync(file, "tasks");

                    task.Attachments.Add(new TaskAttachment
                    {
                        FileName = file.FileName,
                        FilePath = filePath,
                        CreatedAt = _dateTimeProvider.Now
                    });

                }
            }

            await _taskRepository.UpdateAsync(task);

            if (assignmentEmailRecipients.Count > 0)
            {
                var taskUrl = ClientAppUrlHelper.GetTaskUrl(_configuration, task.Id);
                await Task.WhenAll(assignmentEmailRecipients.Select(employee =>
                    _emailService.SendTaskAssignedEmailAsync(
                        employee.Email,
                        updatedByName,
                        task.TaskName,
                        task.Priority.ToString(),
                        task.Deadline,
                        taskUrl,
                        "assigned a task to you.")));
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

                AssignedToIds = task.TaskAssignees
                    .Select(x => x.EmployeeId)
                    .ToList(),
           

                AssignedToNames = task.TaskAssignees
                .Select(x => $"{x.Employee.FirstName} {x.Employee.LastName}")
                .ToList(),

                AssignedById = task.AssignedById,

                AssignedByName = assignedByName,

                Deadline = task.Deadline,
                DeadlineHasTime = task.DeadlineHasTime,
                Priority = task.Priority,
                Description = task.Description,
                Status = task.Status,

                CreatedAt = task.CreatedAt,
                StartedAt = task.StartedAt,
                CompletedAt = task.CompletedAt,
                WorkedHours = task.WorkedHours,
                WorkedTime = TaskMetricsHelper.GetWorkingHours(task, _dateTimeProvider.Now),
                WorkingHours = TaskMetricsHelper.GetWorkingHours(task, _dateTimeProvider.Now),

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