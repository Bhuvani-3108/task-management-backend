using DigiTask.Application.Interfaces;
using MediatR;

namespace DigiTask.Application.Features.SubTasks.Commands.DeleteSubTask
{
    public class DeleteSubTaskCommand : IRequest<bool>
    {
        public int Id { get; set; }
    }

    public class DeleteSubTaskCommandHandler
        : IRequestHandler<DeleteSubTaskCommand, bool>
    {
        private readonly ISubTaskRepository _subTaskRepository;
        private readonly IDateTimeProvider _dateTimeProvider;

        public DeleteSubTaskCommandHandler(
            ISubTaskRepository subTaskRepository,
            IDateTimeProvider dateTimeProvider)
        {
            _subTaskRepository = subTaskRepository;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<bool> Handle(
            DeleteSubTaskCommand request,
            CancellationToken cancellationToken)
        {
            var subTask = await _subTaskRepository
                .GetByIdAsync(request.Id);

            if (subTask is null)
            {
                throw new KeyNotFoundException(
                    "Sub task not found.");
            }

            subTask.IsDeleted = true;
            subTask.DeletedAt = _dateTimeProvider.Now;

            await _subTaskRepository.UpdateAsync(subTask);

            return true;
        }
    }
}