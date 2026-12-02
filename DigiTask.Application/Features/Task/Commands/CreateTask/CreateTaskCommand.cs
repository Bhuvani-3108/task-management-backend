using DigiTask.Application.Common.Helpers;
using DigiTask.Application.Common.Validation;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Configuration;
using System.Linq;
using System.Threading.Tasks;

namespace DigiTask.Application.Features.Tasks.Commands.CreateTask
{
    public class CreateTaskCommand : IRequest<TaskDto>
    {
        public string TaskName { get; set; } = string.Empty;

        public int Department { get; set; }
        public List<int> AssignedToIds { get; set; } = new();

        [BindNever]
        public int AssignedById { get; set; }

        [BindNever]
        public RoleType AssignedByRole { get; set; }

        public DateTime Deadline { get; set; }

        public bool DeadlineHasTime { get; set; } = true;

        public PriorityType Priority { get; set; }

        public string? Description { get; set; } 

        public List<IFormFile>? Images { get; set; }
    }

    public class CreateTaskCommandHandler
        : IRequestHandler<CreateTaskCommand, TaskDto>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly IFileService _fileService;
        private readonly INotificationService _notificationService;
        private readonly IUserDisplayService _userDisplayService;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;


        public CreateTaskCommandHandler(
            ITaskRepository taskRepository,
            IEmployeeRepository employeeRepository,
            IDateTimeProvider dateTimeProvider,
            IFileService fileService,
            IUserDisplayService userDisplayService,
            INotificationService notificationService,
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
            _configuration = configuration;


        }
        public async Task<TaskDto> Handle(
            CreateTaskCommand request,
            CancellationToken cancellationToken)
        {
            request.Deadline = TaskValidation.NormalizeDeadline(
                request.Deadline,
                request.DeadlineHasTime);
            TaskValidation.Validate(request, _dateTimeProvider);
            TaskValidation.ValidateImages(request.Images);

            var assignedEmployees = await _employeeRepository.GetByIdsAsync(request.AssignedToIds);
            var employeesById = assignedEmployees.ToDictionary(employee => employee.Id);

            foreach (var employeeId in request.AssignedToIds)
            {
                if (!employeesById.TryGetValue(employeeId, out var employee))
                    throw new KeyNotFoundException("Assigned employee not found.");

                if (!employee.IsActive)
                    throw new ArgumentException("Cannot assign task to an inactive employee.");

                if (employee.Department != request.Department)
                    throw new ArgumentException("Selected employee does not belong to the selected department.");

            }

            var assignedByName =
                await _userDisplayService.GetUserDisplayName(
                    request.AssignedById,
                    request.AssignedByRole);

            var task = new TaskEntity
            {
                TaskName = request.TaskName.Trim(),
                Department = request.Department,
                AssignedToId = request.AssignedToIds.First(),
                AssignedById = request.AssignedById,
                Deadline = request.Deadline,
                DeadlineHasTime = request.DeadlineHasTime,
                Priority = request.Priority,
                Description = request.Description?.Trim() ?? string.Empty,
                AssignedByRole = request.AssignedByRole,
                CreatedAt = _dateTimeProvider.Now

            };

            if (request.Images != null && request.Images.Count > 0)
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

            task.Activities.Add(new TaskActivityEntity
            {
                Task = task,
                ActivityType = TaskActivityType.TaskCreated,
                ChangedById = request.AssignedById,
                ChangedByRole = request.AssignedByRole,
                CreatedAt = _dateTimeProvider.Now
            });

            foreach (var employeeId in request.AssignedToIds)
            {
                task.TaskAssignees.Add(new TaskAssignee
                {
                    Task = task,
                    EmployeeId = employeeId,
                    Employee = employeesById[employeeId]
                });


                task.Activities.Add(new TaskActivityEntity
                {
                    Task = task,
                    ActivityType = TaskActivityType.TaskAssigned,
                    ChangedById = request.AssignedById,
                    ChangedByRole = request.AssignedByRole,
                    AssignedToId = employeeId,
                    CreatedAt = _dateTimeProvider.Now
                });
            }

            var createdTask = await _taskRepository.CreateAsync(task);

            var emailRecipients = new List<EmployeeEntity>();
            foreach (var employeeId in request.AssignedToIds)
            {
                var employee = employeesById[employeeId];

                if (employee.Id == request.AssignedById &&
                    employee.Role == request.AssignedByRole)
                {
                    continue;
                }

                await _notificationService.SendNotificationAsync(
                    employee.Id,
                    employee.Role,
                    "New Task Assigned",
                    $"New task '{createdTask.TaskName}' assigned by {assignedByName}.",
                    NotificationType.TaskAssigned,
                    createdTask.Id);

                emailRecipients.Add(employee);
            }

            var taskUrl = ClientAppUrlHelper.GetTaskUrl(_configuration, createdTask.Id);
            await Task.WhenAll(emailRecipients.Select(employee =>
                _emailService.SendTaskAssignedEmailAsync(
                    employee.Email,
                    assignedByName,
                    createdTask.TaskName,
                    createdTask.Priority.ToString(),
                    createdTask.Deadline,
                    taskUrl,
                    "assigned a task to you.")));

            return new TaskDto
            {
                Id = createdTask.Id,
                TaskName = createdTask.TaskName,
                Department = createdTask.Department,
                AssignedToIds = createdTask.TaskAssignees
                    .Select(x => x.EmployeeId)
                    .ToList(),
                AssignedToNames = createdTask.TaskAssignees
                    .Select(x => $"{x.Employee.FirstName} {x.Employee.LastName}")
                    .ToList(),
                AssignedById = createdTask.AssignedById,
                AssignedByName = assignedByName,
                Deadline = createdTask.Deadline,
                DeadlineHasTime = createdTask.DeadlineHasTime,
                Priority = createdTask.Priority,
                Description = createdTask.Description,
                Status = createdTask.Status,
                CreatedAt = createdTask.CreatedAt,
                StartedAt = createdTask.StartedAt,
                CompletedAt = createdTask.CompletedAt,
                WorkedTime = "0 mins",
                WorkingHours = "0 mins",
                Attachments = createdTask.Attachments
                    .Select(x => new TaskAttachmentDto
                    {
                        Id = x.Id,
                        FileName = x.FileName,
                        FilePath = x.FilePath
                    })
                    .ToList(),
            };
        }
    }
}