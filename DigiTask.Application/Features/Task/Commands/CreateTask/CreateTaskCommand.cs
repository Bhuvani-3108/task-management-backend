


//using DigiTask.Application.Common.Validation;
//using DigiTask.Application.DTOs;
//using DigiTask.Application.Interfaces;
//using DigiTask.Core.Entities;
//using DigiTask.Core.Enum;
//using MediatR;
//using Microsoft.AspNetCore.Http;
//using Microsoft.AspNetCore.Mvc.ModelBinding;


//namespace DigiTask.Application.Features.Tasks.Commands.CreateTask
//{
//    public class CreateTaskCommand : IRequest<TaskDto>
//    {
//        public string TaskName { get; set; } = string.Empty;

//        public DepartmentType Department { get; set; }

//        public int AssignedToId { get; set; }

//        [BindNever]
//        public int AssignedById { get; set; }

//        [BindNever]
//        public RoleType AssignedByRole { get; set; }

//        public DateTime Deadline { get; set; }

//        public PriorityType Priority { get; set; }

//        public string Description { get; set; } = string.Empty;

//        public List<IFormFile>? Images { get; set; }
//    }

//    public class CreateTaskCommandHandler
//        : IRequestHandler<CreateTaskCommand, TaskDto>
//    {
//        private readonly ITaskRepository _taskRepository;
//        private readonly IEmployeeRepository _employeeRepository;
//        private readonly IDateTimeProvider _dateTimeProvider;
//        private readonly IFileService _fileService;
//        //private readonly INotificationRepository _notificationRepository;
//        private readonly INotificationService _notificationService;

//        public CreateTaskCommandHandler(
//            ITaskRepository taskRepository,
//            IEmployeeRepository employeeRepository,
//            IDateTimeProvider dateTimeProvider,
//            IFileService fileService,
//            INotificationService notificationService)

//        {
//            _taskRepository = taskRepository;
//            _employeeRepository = employeeRepository;
//            _dateTimeProvider = dateTimeProvider;
//            _fileService = fileService;
//            _notificationService = notificationService;

//        }
//        public async Task<TaskDto> Handle(
//    CreateTaskCommand request,
//    CancellationToken cancellationToken)
//        {
//            // Validation
//            TaskValidation.Validate(request, _dateTimeProvider);
//            TaskValidation.ValidateImages(request.Images);

//            var assignedEmployee =
//                await _employeeRepository.GetByIdAsync(request.AssignedToId);

//            if (assignedEmployee == null)
//                throw new KeyNotFoundException("Assigned employee not found.");

//            var assignedByEmployee =
//                await _employeeRepository.GetByIdAsync(request.AssignedById);

//            if (assignedByEmployee == null)
//                throw new KeyNotFoundException("Assigned by employee not found.");

//            if (assignedEmployee.Department != request.Department)
//            {
//                throw new ArgumentException(
//                    "Selected employee does not belong to the selected department.");
//            }

//            var task = new TaskEntity
//            {
//                TaskName = request.TaskName.Trim(),
//                Department = request.Department,
//                AssignedToId = request.AssignedToId,
//                AssignedById = request.AssignedById,
//                Deadline = request.Deadline,
//                Priority = request.Priority,
//                Description = request.Description.Trim(),
//                //Status = TaskStatusType.ToDo,
//                AssignedByRole = request.AssignedByRole,
//                CreatedAt = _dateTimeProvider.Now

//            };

//            if (request.Images != null && request.Images.Count > 0)
//            {
//                foreach (var file in request.Images)
//                {
//                    var filePath =
//                        await _fileService.UploadFileAsync(file, "tasks");

//                    task.Attachments.Add(new TaskAttachment
//                    {
//                        FileName = file.FileName,
//                        FilePath = filePath,
//                        CreatedAt = _dateTimeProvider.Now
//                    });
//                }
//            }

//            var createdTask =
//                await _taskRepository.CreateAsync(task);

//            await _notificationService.SendNotificationAsync(
//                createdTask.AssignedToId,
//                $"New task assigned : {createdTask.TaskName}");

//            return new TaskDto
//            {
//                Id = createdTask.Id,
//                TaskName = createdTask.TaskName,
//                Department = createdTask.Department,

//                AssignedToId = createdTask.AssignedToId,
//                AssignedToName =
//                    $"{assignedEmployee.FirstName} {assignedEmployee.LastName}",

//                AssignedById = createdTask.AssignedById,
//                AssignedByName =
//                    $"{assignedByEmployee.FirstName} {assignedByEmployee.LastName}",

//                Deadline = createdTask.Deadline,
//                Priority = createdTask.Priority,
//                Description = createdTask.Description,
//                Status = createdTask.Status,

//                CreatedAt = createdTask.CreatedAt,
//                StartedAt = createdTask.StartedAt,
//                CompletedAt = createdTask.CompletedAt,
//                WorkedHours = createdTask.WorkedHours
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
using Microsoft.AspNetCore.Mvc.ModelBinding;


namespace DigiTask.Application.Features.Tasks.Commands.CreateTask
{
    public class CreateTaskCommand : IRequest<TaskDto>
    {
        public string TaskName { get; set; } = string.Empty;

        public DepartmentType Department { get; set; }

        public int AssignedToId { get; set; }

        [BindNever]
        public int AssignedById { get; set; }

        [BindNever]
        public RoleType AssignedByRole { get; set; }

        public DateTime Deadline { get; set; }

        public PriorityType Priority { get; set; }

        public string Description { get; set; } = string.Empty;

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

        public CreateTaskCommandHandler(
            ITaskRepository taskRepository,
            IEmployeeRepository employeeRepository,
            IDateTimeProvider dateTimeProvider,
            IFileService fileService,
            IUserDisplayService userDisplayService,
            INotificationService notificationService)

        {
            _taskRepository = taskRepository;
            _employeeRepository = employeeRepository;
            _dateTimeProvider = dateTimeProvider;
            _fileService = fileService;
            _notificationService = notificationService;
            _userDisplayService = userDisplayService; 


        }
        public async Task<TaskDto> Handle(
    CreateTaskCommand request,
    CancellationToken cancellationToken)
        {
            // Validation
            TaskValidation.Validate(request, _dateTimeProvider);
            TaskValidation.ValidateImages(request.Images);

            var assignedEmployee =
                await _employeeRepository.GetByIdAsync(request.AssignedToId);

            if (assignedEmployee == null)
                throw new KeyNotFoundException("Assigned employee not found.");

            if (!assignedEmployee.IsActive)
            {
                throw new ArgumentException(
                    "Cannot assign task to an inactive employee.");
            }


            var assignedByName =
                await _userDisplayService.GetUserDisplayName(
                    request.AssignedById,
                    request.AssignedByRole);

            if (assignedEmployee.Department != request.Department)
            {
                throw new ArgumentException(
                    "Selected employee does not belong to the selected department.");
            }

            var task = new TaskEntity
            {
                TaskName = request.TaskName.Trim(),
                Department = request.Department,
                AssignedToId = request.AssignedToId,
                AssignedById = request.AssignedById,
                Deadline = request.Deadline,
                Priority = request.Priority,
                Description = request.Description.Trim(),
                //Status = TaskStatusType.ToDo,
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

            var createdTask =
                await _taskRepository.CreateAsync(task);

            await _notificationService.SendNotificationAsync(
                createdTask.AssignedToId,
                $"New task assigned : {createdTask.TaskName}");

            return new TaskDto
            {
                Id = createdTask.Id,
                TaskName = createdTask.TaskName,
                Department = createdTask.Department,

                AssignedToId = createdTask.AssignedToId,
                AssignedToName =
                    $"{assignedEmployee.FirstName} {assignedEmployee.LastName}",

                AssignedById = createdTask.AssignedById,
                //AssignedByName =
                //    $"{assignedByEmployee.FirstName} {assignedByEmployee.LastName}",
                AssignedByName = assignedByName,
                Deadline = createdTask.Deadline,
                Priority = createdTask.Priority,
                Description = createdTask.Description,
                Status = createdTask.Status,

                CreatedAt = createdTask.CreatedAt,
                StartedAt = createdTask.StartedAt,
                CompletedAt = createdTask.CompletedAt,
                WorkedHours = createdTask.WorkedHours
            };
        }
    }
}