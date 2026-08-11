using DigiTask.Application.Interfaces;
using MediatR;
using DigiTask.Application.Common.Validation;

namespace DigiTask.Application.Features.Tasks.Commands.DeleteTask
{
    public class DeleteTaskCommand : IRequest<bool>
    {
        public int Id { get; set; }
    }

    public class DeleteTaskCommandHandler
        : IRequestHandler<DeleteTaskCommand, bool>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly ICurrentUserService _currentUserService;

        public DeleteTaskCommandHandler(
            ITaskRepository taskRepository,
            IDateTimeProvider dateTimeProvider,
            ICurrentUserService currentUserService)
        {
            _taskRepository = taskRepository;
            _dateTimeProvider = dateTimeProvider;
            _currentUserService = currentUserService;
        }

        public async Task<bool> Handle(
            DeleteTaskCommand request,
            CancellationToken cancellationToken)
        {
            var task = await _taskRepository
                .GetByIdAsync(request.Id);

            if (task is null)
            {
                throw new KeyNotFoundException(
                    "Task not found.");
            }

            TaskValidation.ValidateEditPermission(task, _currentUserService.UserId, _currentUserService.Role);

            task.IsDeleted = true;
            task.DeletedAt = _dateTimeProvider.Now;

            await _taskRepository.UpdateAsync(task);

            return true;
        }
    }
}
