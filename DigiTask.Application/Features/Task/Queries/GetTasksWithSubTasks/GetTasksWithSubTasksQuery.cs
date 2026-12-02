using DigiTask.Application.Common.Helpers;
using DigiTask.Application.Common.Models;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Tasks.Queries.GetTasksWithSubTasks
{
    public class GetTasksWithSubTasksQuery : IRequest<PagedResult<TaskWithSubTasksDto>>
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? Search { get; set; }
        public TaskStatusType? Status { get; set; }
        public PriorityType? Priority { get; set; }
        public int? Department { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class GetTasksWithSubTasksQueryHandler
        : IRequestHandler<GetTasksWithSubTasksQuery, PagedResult<TaskWithSubTasksDto>>
    {
        private readonly ITaskRepository _taskRepository;

        public GetTasksWithSubTasksQueryHandler(
            ITaskRepository taskRepository)
        {
            _taskRepository = taskRepository;
        }

        public async Task<PagedResult<TaskWithSubTasksDto>> Handle(
            GetTasksWithSubTasksQuery request,
            CancellationToken cancellationToken)
        {
            var (items, totalCount) = await _taskRepository.GetAllAsync(
                request.Page,
                request.PageSize,
                request.Search,
                request.Status,
                request.Priority,
                request.Department,
                false,
                null,
                null,
                request.FromDate,
                request.ToDate);

            var result = items.Select(task => new TaskWithSubTasksDto
            {
                Id = task.Id,
                TaskName = task.TaskName,
                WorkedTime = TaskMetricsHelper.GetWorkingHours(task),
                WorkingHours = TaskMetricsHelper.GetWorkingHours(task),

                SubTasks = task.SubTasks.Select(st => new SubTaskDto
                {
                    Id = st.Id,
                    TaskId = st.TaskId,
                    SubTaskName = st.SubTaskName,

                    AssignedToId = st.AssignedToId,
                    AssignedToName = st.AssignedTo != null
                        ? $"{st.AssignedTo.FirstName} {st.AssignedTo.LastName}"
                        : string.Empty,
                    Deadline = st.Deadline,
                    DeadlineHasTime = st.DeadlineHasTime,
                    Priority = st.Priority,
                    Description = st.Description,
                    Status = st.Status,

                    CreatedAt = st.CreatedAt,
                    StartedAt = st.StartedAt,
                    CompletedAt = st.CompletedAt,

                    WorkedTime = TaskMetricsHelper.GetWorkingHours(st),
                    WorkingHours = TaskMetricsHelper.GetWorkingHours(st)
                }).ToList()
            }).ToList();

            return new PagedResult<TaskWithSubTasksDto>
            {
                Items = result,
                TotalCount = totalCount,
                CurrentPage = request.Page,
                PageSize = request.PageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / request.PageSize)
            };
        }
    }
}