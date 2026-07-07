using DigiTask.Application.Interfaces;
using MediatR;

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

        public DeleteTaskCommandHandler(
            ITaskRepository taskRepository,
            IDateTimeProvider dateTimeProvider)
        {
            _taskRepository = taskRepository;
            _dateTimeProvider = dateTimeProvider;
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

            task.IsDeleted = true;
            task.DeletedAt = _dateTimeProvider.Now;

            await _taskRepository.UpdateAsync(task);

            return true;
        }
    }
}