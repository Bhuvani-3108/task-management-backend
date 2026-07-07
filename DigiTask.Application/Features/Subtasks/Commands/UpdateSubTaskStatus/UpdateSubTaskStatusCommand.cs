
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace DigiTask.Application.Features.SubTasks.Commands.UpdateSubTaskStatus
{
    public class UpdateSubTaskStatusCommand : IRequest<bool>
    {
        public int Id { get; set; }

        public TaskStatusType Status { get; set; }
    }

    public class UpdateSubTaskStatusCommandHandler
        : IRequestHandler<UpdateSubTaskStatusCommand, bool>
    {
        private readonly ISubTaskRepository _subTaskRepository;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly INotificationService _notificationService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IEmployeeRepository _employeeRepository;

        public UpdateSubTaskStatusCommandHandler(
            ISubTaskRepository subTaskRepository,
            IDateTimeProvider dateTimeProvider,
            INotificationService notificationService,
            IHttpContextAccessor httpContextAccessor,
            IEmployeeRepository employeeRepository)
        {
            _subTaskRepository = subTaskRepository;
            _dateTimeProvider = dateTimeProvider;
            _notificationService = notificationService;
            _httpContextAccessor = httpContextAccessor;
            _employeeRepository = employeeRepository;
        }

        public async Task<bool> Handle(
            UpdateSubTaskStatusCommand request,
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


            subTask.Status = request.Status;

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


            if (oldStatus != request.Status)
            {
                int notifyEmployeeId;

                if (currentEmployeeId == subTask.AssignedToId)
                {
                    notifyEmployeeId = subTask.AssignedById;
                }
                else
                {
                    notifyEmployeeId = subTask.AssignedToId;
                }

                await _notificationService.SendNotificationAsync(
                    notifyEmployeeId,
                    $"SubTask '{subTask.SubTaskName}' status changed to {request.Status} by {updatedBy.FirstName}");
            }

            await _subTaskRepository.UpdateAsync(subTask);

            return true;
        }
    }
}