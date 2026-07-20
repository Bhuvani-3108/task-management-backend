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
                null,
                null,
                null,
                null,
                false,
                null,
                null);

            var result = items.Select(task => new TaskWithSubTasksDto
            {
                Id = task.Id,
                TaskName = task.TaskName,

                SubTasks = task.SubTasks.Select(st => new SubTaskDto
                {
                    Id = st.Id,
                    TaskId = st.TaskId,
                    SubTaskName = st.SubTaskName,

                    AssignedToId = st.AssignedToId,
                    Deadline = st.Deadline,
                    Priority = st.Priority,
                    Description = st.Description,
                    Status = st.Status,

                    CreatedAt = st.CreatedAt,
                    StartedAt = st.StartedAt,
                    CompletedAt = st.CompletedAt,

                    WorkedTime =
                        st.StartedAt.HasValue &&
                        st.CompletedAt.HasValue
                        ? (st.CompletedAt.Value - st.StartedAt.Value)
                            .ToString(@"hh\\:mm\\:ss")
                        : null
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