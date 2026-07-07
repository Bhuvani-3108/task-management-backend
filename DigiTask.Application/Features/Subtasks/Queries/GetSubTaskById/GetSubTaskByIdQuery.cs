using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using MediatR;

namespace DigiTask.Application.Features.SubTasks.Queries.GetSubTaskById
{
    public class GetSubTaskByIdQuery : IRequest<SubTaskDto>
    {
        public int Id { get; set; }
    }

    public class GetSubTaskByIdQueryHandler
        : IRequestHandler<GetSubTaskByIdQuery, SubTaskDto>
    {
        private readonly ISubTaskRepository _subTaskRepository;
        private readonly IEmployeeRepository _employeeRepository;

        public GetSubTaskByIdQueryHandler(
            ISubTaskRepository subTaskRepository,
            IEmployeeRepository employeeRepository)
        {
            _subTaskRepository = subTaskRepository;
            _employeeRepository = employeeRepository;
        }

        public async Task<SubTaskDto> Handle(
            GetSubTaskByIdQuery request,
            CancellationToken cancellationToken)
        {
            var subTask =
                await _subTaskRepository.GetByIdAsync(request.Id);

            if (subTask is null)
                throw new KeyNotFoundException(
                    "Sub task not found.");

            var employee =
                await _employeeRepository.GetByIdAsync(
                    subTask.AssignedToId);

            return new SubTaskDto
            {
                Id = subTask.Id,
                TaskId = subTask.TaskId,
                SubTaskName = subTask.SubTaskName,

                AssignedToId = subTask.AssignedToId,
                AssignedToName = employee != null
                    ? $"{employee.FirstName} {employee.LastName}"
                    : string.Empty,

                Deadline = subTask.Deadline,
                Priority = subTask.Priority,
                Description = subTask.Description,
                Status = subTask.Status,

                CreatedAt = subTask.CreatedAt,
                StartedAt = subTask.StartedAt,
                CompletedAt = subTask.CompletedAt,

                WorkedHours = subTask.WorkedHours,

                //WorkedTime = subTask.WorkedHours.HasValue
                //    ? TimeSpan.FromHours(
                //        subTask.WorkedHours.Value)
                //        .ToString(@"hh\:mm\:ss")
                //    : null
            };
        }
    }
}