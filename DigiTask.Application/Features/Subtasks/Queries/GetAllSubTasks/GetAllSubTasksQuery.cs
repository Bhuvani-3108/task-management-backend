using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using MediatR;

namespace DigiTask.Application.Features.SubTasks.Queries.GetAllSubTasks
{
    public class GetAllSubTasksQuery
        : IRequest<List<SubTaskDto>>
    {
    }

    public class GetAllSubTasksQueryHandler
        : IRequestHandler<
            GetAllSubTasksQuery,
            List<SubTaskDto>>
    {
        private readonly ISubTaskRepository _subTaskRepository;
        private readonly IEmployeeRepository _employeeRepository;

        public GetAllSubTasksQueryHandler(
            ISubTaskRepository subTaskRepository,
            IEmployeeRepository employeeRepository)
        {
            _subTaskRepository = subTaskRepository;
            _employeeRepository = employeeRepository;
        }

        public async Task<List<SubTaskDto>> Handle(
            GetAllSubTasksQuery request,
            CancellationToken cancellationToken)
        {
            var subTasks =
                await _subTaskRepository.GetAllAsync();

            var result = new List<SubTaskDto>();

            foreach (var subTask in subTasks)
            {
                var employee =
                    await _employeeRepository.GetByIdAsync(
                        subTask.AssignedToId);

                result.Add(new SubTaskDto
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

                    //CreatedAt = subTask.CreatedAt,
                    //StartedAt = subTask.StartedAt,
                    //CompletedAt = subTask.CompletedAt,

                    //WorkedHours = subTask.WorkedHours,

                    //WorkedTime = subTask.WorkedHours.HasValue
                    //    ? TimeSpan.FromHours(
                    //        subTask.WorkedHours.Value)
                    //        .ToString(@"hh\:mm\:ss")
                    //    : null
                });
            }

            return result;
        }
    }
}