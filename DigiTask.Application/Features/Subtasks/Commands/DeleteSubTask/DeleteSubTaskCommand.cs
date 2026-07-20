using DigiTask.Application.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DigiTask.Application.Features.SubTasks.Commands.DeleteSubTask
{
    public class DeleteSubTaskCommand : IRequest<bool>
    {
        public int Id { get; set; }
        [BindNever]
        public int DeletedById { get; set; }
    }

    public class DeleteSubTaskCommandHandler
        : IRequestHandler<DeleteSubTaskCommand, bool>
    {
        private readonly ISubTaskRepository _subTaskRepository;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly ITaskRepository _taskRepository;


        public DeleteSubTaskCommandHandler(
            ISubTaskRepository subTaskRepository,
             ITaskRepository taskRepository,
            IDateTimeProvider dateTimeProvider)
        {
            _subTaskRepository = subTaskRepository;
            _taskRepository = taskRepository;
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
            var task = await _taskRepository.GetByIdAsync(subTask.TaskId);

            if (task == null)
                throw new KeyNotFoundException("Task not found.");

            task.Activities.Add(new TaskActivityEntity
            {
                TaskId = task.Id,
                ActivityType = TaskActivityType.SubTaskDeleted,
                ChangedById = request.DeletedById,
                OldValue = subTask.SubTaskName,
                CreatedAt = _dateTimeProvider.Now
            });

            subTask.IsDeleted = true;
            subTask.DeletedAt = _dateTimeProvider.Now;

            await _subTaskRepository.UpdateAsync(subTask);
            await _taskRepository.UpdateAsync(task);


            return true;
        }
    }
}