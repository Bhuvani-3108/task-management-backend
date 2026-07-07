
//using DigiTask.Application.DTOs;
//using DigiTask.Application.Interfaces;
//using DigiTask.Core.Entities;
//using DigiTask.Core.Enum;
//using MediatR;
//using Microsoft.AspNetCore.Http;
//using System.Text.Json.Serialization;

//namespace DigiTask.Application.Features.Tasks.Commands.UpdateTask
//{
//    public class UpdateTaskCommand : IRequest<TaskDto>
//    {
//        [JsonIgnore]
//        public int Id { get; set; }

//        public string? TaskName { get; set; }

//        public DepartmentType? Department { get; set; }

//        public int? AssignedToId { get; set; }

//        public DateTime? Deadline { get; set; }

//        public PriorityType? Priority { get; set; }

//        public string? Description { get; set; }

//        public TaskStatusType? Status { get; set; }

//        public List<IFormFile>? Images { get; set; }
//    }

//    public class UpdateTaskCommandHandler
//        : IRequestHandler<UpdateTaskCommand, TaskDto>
//    {
//        private readonly ITaskRepository _taskRepository;
//        private readonly IEmployeeRepository _employeeRepository;
//        private readonly IDateTimeProvider _dateTimeProvider;
//        private readonly IFileService _fileService;
//        private readonly INotificationService _notificationService;
//        private readonly IHttpContextAccessor _httpContextAccessor;


//        public UpdateTaskCommandHandler(
//            ITaskRepository taskRepository,
//            IEmployeeRepository employeeRepository,
//            IDateTimeProvider dateTimeProvider,
//            INotificationService notificationService,
//            IHttpContextAccessor httpContextAccessor,
//            IFileService fileService)
//        {
//            _taskRepository = taskRepository;
//            _employeeRepository = employeeRepository;
//            _dateTimeProvider = dateTimeProvider;
//            _fileService = fileService;
//            _notificationService = notificationService;
//            _httpContextAccessor = httpContextAccessor;
//        }

//        public async Task<TaskDto> Handle(
//            UpdateTaskCommand request,
//            CancellationToken cancellationToken)
//        {
//            var task = await _taskRepository.GetByIdAsync(request.Id);
//            var employeeIdClaim = _httpContextAccessor
//    .HttpContext?
//    .User?
//    .FindFirst("EmployeeId")?.Value;

//            if (string.IsNullOrEmpty(employeeIdClaim))
//                throw new UnauthorizedAccessException();

//            var currentEmployeeId = int.Parse(employeeIdClaim);

//            var updatedBy =
//                await _employeeRepository.GetByIdAsync(currentEmployeeId);

//            if (updatedBy == null)
//                throw new KeyNotFoundException("Employee not found.");

//            if (task is null)
//                throw new KeyNotFoundException("Task not found.");

//            if (task.Status == TaskStatusType.Completed)
//            {
//                throw new InvalidOperationException(
//                    "Completed task cannot be updated.");
//            }


//            if (!string.IsNullOrWhiteSpace(request.TaskName))
//                task.TaskName = request.TaskName.Trim();

//            if (!string.IsNullOrWhiteSpace(request.Description))
//                task.Description = request.Description.Trim();

//            if (request.Priority.HasValue)
//                task.Priority = request.Priority.Value;

//            if (request.Deadline.HasValue)
//            {
//                if (request.Deadline <= _dateTimeProvider.Now)
//                    throw new ArgumentException("Invalid deadline.");

//                task.Deadline = request.Deadline.Value;
//            }

//            if (request.Department.HasValue)
//                task.Department = request.Department.Value;

//            if (request.AssignedToId.HasValue)
//            {
//                var employee =
//                    await _employeeRepository.GetByIdAsync(
//                        request.AssignedToId.Value);

//                if (employee is null)
//                    throw new KeyNotFoundException(
//                        "Employee not found.");

//                if (task.AssignedToId != request.AssignedToId.Value)
//                {
//                    task.AssignedToId = request.AssignedToId.Value;
//                    await _notificationService.SendNotificationAsync(
//                        task.AssignedToId,
//                        $"New task assigned : {task.TaskName}");

//                }
//            }
//            var oldStatus = task.Status;

//            if (request.Status.HasValue)
//            {
//                task.Status = request.Status.Value;

//                if (oldStatus != request.Status.Value)
//                {
//                    int notifyEmployeeId;

//                    if (currentEmployeeId == task.AssignedToId)
//                    {
//                        notifyEmployeeId = task.AssignedById;
//                    }
//                    else
//                    {
//                        notifyEmployeeId = task.AssignedToId;
//                    }

//                    await _notificationService.SendNotificationAsync(
//                        notifyEmployeeId,
//                        $"Task '{task.TaskName}' status changed to {task.Status} by {updatedBy.FirstName}");
//                }

//                if (request.Status == TaskStatusType.InProgress &&
//                    task.StartedAt == null)
//                {
//                    task.StartedAt = _dateTimeProvider.Now;
//                }


//                if (request.Status == TaskStatusType.Done && task.WorkedHours == null)
//                {
//                    if (task.StartedAt.HasValue)
//                    {
//                        task.WorkedHours =
//                            (_dateTimeProvider.Now -
//                             task.StartedAt.Value)
//                            .TotalHours;
//                    }
//                }

//                    if (request.Status == TaskStatusType.Completed &&
//                        task.CompletedAt == null)
//                    {
//                        task.CompletedAt = _dateTimeProvider.Now;
//                    }

//            }

//                if (request.Images != null &&
//                request.Images.Count > 0)
//            {
//                var allowedExtensions =
//                    new[] { ".jpg", ".jpeg", ".png", ".webp" };

//                foreach (var file in request.Images)
//                {
//                    var extension =
//                        Path.GetExtension(file.FileName)
//                            .ToLower();

//                    if (!allowedExtensions.Contains(extension))
//                        throw new ArgumentException(
//                            "Only image files are allowed.");

//                    if (file.Length > 2 * 1024 * 1024)
//                        throw new ArgumentException(
//                            "Image size must be less than 2 MB.");

//                    var filePath =
//                        await _fileService.UploadFileAsync(
//                            file,
//                            "tasks");

//                    task.Attachments.Add(
//                        new TaskAttachment
//                        {
//                            FileName = file.FileName,
//                            FilePath = filePath,
//                            CreatedAt = _dateTimeProvider.Now
//                        });
//                }
//            }

//            await _taskRepository.UpdateAsync(task);


//            return new TaskDto
//            {
//                Id = task.Id,
//                TaskName = task.TaskName,
//                Department = task.Department,

//                AssignedToId = task.AssignedToId,
//                AssignedToName = task.AssignedTo != null
//                    ? $"{task.AssignedTo.FirstName} {task.AssignedTo.LastName}"
//                    : string.Empty,

//                AssignedById = task.AssignedById,
//                AssignedByName = task.AssignedBy != null
//                    ? $"{task.AssignedBy.FirstName} {task.AssignedBy.LastName}"
//                    : string.Empty,

//                Deadline = task.Deadline,
//                Priority = task.Priority,
//                Description = task.Description,
//                Status = task.Status,

//                CreatedAt = task.CreatedAt,
//                StartedAt = task.StartedAt,
//                CompletedAt = task.CompletedAt,
//                WorkedHours = task.WorkedHours,

//                Attachments = task.Attachments
//                    .Select(x => new TaskAttachmentDto
//                    {
//                        Id = x.Id,
//                        FileName = x.FileName,
//                        FilePath = x.FilePath
//                    })
//                    .ToList()
//            };
//        }
//    }
//}








using DigiTask.Application.Common.Validation;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Http;
using System.Text.Json.Serialization;

namespace DigiTask.Application.Features.Tasks.Commands.UpdateTask
{
    public class UpdateTaskCommand : IRequest<TaskDto>
    {
        [JsonIgnore]
        public int Id { get; set; }

        public string? TaskName { get; set; }

        public DepartmentType? Department { get; set; }

        public int? AssignedToId { get; set; }

        public DateTime? Deadline { get; set; }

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



        public UpdateTaskCommandHandler(
            ITaskRepository taskRepository,
            IEmployeeRepository employeeRepository,
            IDateTimeProvider dateTimeProvider,
            INotificationService notificationService,
            IUserDisplayService userDisplayService,
            IFileService fileService)
        {
            _taskRepository = taskRepository;
            _employeeRepository = employeeRepository;
            _dateTimeProvider = dateTimeProvider;
            _fileService = fileService;
            _notificationService = notificationService;
            _userDisplayService = userDisplayService;

        }
        public async Task<TaskDto> Handle(
            UpdateTaskCommand request,
            CancellationToken cancellationToken)
        {
            var task = await _taskRepository.GetByIdAsync(request.Id);

            TaskValidation.Validate(
                request,
                task,
                _dateTimeProvider);

            TaskValidation.ValidateImages(request.Images);

            var updatedByName =
                await _userDisplayService.GetUserDisplayName(
                    request.UpdatedById,
                    request.UpdatedByRole);

            if (!string.IsNullOrWhiteSpace(request.TaskName))
                task.TaskName = request.TaskName.Trim();

            if (!string.IsNullOrWhiteSpace(request.Description))
                task.Description = request.Description.Trim();

            if (request.Priority.HasValue)
                task.Priority = request.Priority.Value;

            if (request.Deadline.HasValue)
                task.Deadline = request.Deadline.Value;

            if (request.Department.HasValue)
                task.Department = request.Department.Value;

            if (request.AssignedToId.HasValue)
            {
                var employee =
                    await _employeeRepository.GetByIdAsync(
                        request.AssignedToId.Value);

                if (employee == null)
                    throw new KeyNotFoundException("Employee not found.");

                if (!employee.IsActive)
                {
                    throw new ArgumentException(
                        "Cannot assign task to an inactive employee.");
                }

                var departmentToCheck =
                    request.Department ?? task.Department;

                if (employee.Department != departmentToCheck)
                {
                    throw new ArgumentException(
                        "Selected employee does not belong to the selected department.");
                }

                if (task.AssignedToId != request.AssignedToId.Value)
                {
                    task.AssignedToId = request.AssignedToId.Value;

                    await _notificationService.SendNotificationAsync(
                        task.AssignedToId,
                        $"New task assigned : {task.TaskName}");
                }
            }

            var oldStatus = task.Status;

            if (request.Status.HasValue)
            {
                task.Status = request.Status.Value;

                if (oldStatus != request.Status.Value)
                {

                    int notifyEmployeeId =
                            request.UpdatedById == task.AssignedToId
                                ? task.AssignedById
                                : task.AssignedToId;

                    await _notificationService.SendNotificationAsync(
                        notifyEmployeeId,
                        $"Task '{task.TaskName}' status changed to {task.Status} by {updatedByName}");
                }

                if (request.Status == TaskStatusType.InProgress &&
                    task.StartedAt == null)
                {
                    task.StartedAt = _dateTimeProvider.Now;
                }

                if (request.Status == TaskStatusType.Done &&
                    task.WorkedHours == null &&
                    task.StartedAt.HasValue)
                {
                    task.WorkedHours =
                        (_dateTimeProvider.Now -
                         task.StartedAt.Value).TotalHours;
                }

                if (request.Status == TaskStatusType.Completed &&
                    task.CompletedAt == null)
                {
                    task.CompletedAt = _dateTimeProvider.Now;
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
                AssignedToName = task.AssignedTo != null
                    ? $"{task.AssignedTo.FirstName} {task.AssignedTo.LastName}"
                    : string.Empty,

                AssignedById = task.AssignedById,

                //AssignedByName = task.AssignedBy != null
                //    ? $"{task.AssignedBy.FirstName} {task.AssignedBy.LastName}"
                //    : string.Empty,

                AssignedByName = assignedByName,

                Deadline = task.Deadline,
                Priority = task.Priority,
                Description = task.Description,
                Status = task.Status,

                CreatedAt = task.CreatedAt,
                StartedAt = task.StartedAt,
                CompletedAt = task.CompletedAt,
                WorkedHours = task.WorkedHours,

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