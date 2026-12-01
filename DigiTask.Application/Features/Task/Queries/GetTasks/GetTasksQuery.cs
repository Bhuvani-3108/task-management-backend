
using DigiTask.Application.Common.Helpers;
using DigiTask.Application.Common.Models;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DigiTask.Application.Features.Tasks.Queries.GetTasks
{
    public class GetTasksQuery : IRequest<PagedResult<TaskDto>>
    {
        public string? Search { get; set; }
        public TaskStatusType? Status { get; set; }
        public PriorityType? Priority { get; set; }
        public int? Department { get; set; }
        public bool AssignedToMe { get; set; }
        public List<int>? AssignedToIds { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }

    public class GetTasksQueryHandler
        : IRequestHandler<GetTasksQuery, PagedResult<TaskDto>>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly ICurrentUserService _currentUserService;
        private readonly IUserDisplayService _userDisplayService;

        public GetTasksQueryHandler(
         ITaskRepository taskRepository,
         ICurrentUserService currentUserService,
         IUserDisplayService userDisplayService)
        {
            _taskRepository = taskRepository;
            _currentUserService = currentUserService;
            _userDisplayService = userDisplayService;
        }

        public async Task<PagedResult<TaskDto>> Handle(
            GetTasksQuery request,
            CancellationToken cancellationToken)
        {
            int? userId = null;

            if (request.AssignedToMe)
            {
                userId = _currentUserService.UserId;
            }

            var (items, totalCount) =
           await _taskRepository.GetAllAsync(
                request.Page,
                request.PageSize,
                request.Search,
                request.Status,
                request.Priority,
                request.Department,
                request.AssignedToMe,
                userId,
                request.AssignedToIds,
                request.FromDate,
                request.ToDate);

            var result = new List<TaskDto>();

            foreach (var task in items)
            {
                result.Add(new TaskDto
                {
                    Id = task.Id,
                    TaskName = task.TaskName,
                    Department = task.Department,
                    AssignedToIds = task.TaskAssignees
                        .Select(x => x.EmployeeId)
                        .ToList(),

                    AssignedToNames = task.TaskAssignees
                        .Select(x => $"{x.Employee.FirstName} {x.Employee.LastName}")
                        .ToList(),

                    AssignedById = task.AssignedById,
                    AssignedByName =
                        await _userDisplayService.GetUserDisplayName(
                            task.AssignedById,
                            task.AssignedByRole),

                    Deadline = task.Deadline,
                    DeadlineHasTime = task.DeadlineHasTime,
                    Priority = task.Priority,
                    Description = task.Description,
                    Status = task.Status,
                    CreatedAt = task.CreatedAt,
                    StartedAt = task.StartedAt,
                    CompletedAt = task.CompletedAt,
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
                });
            }

            return new PagedResult<TaskDto>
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
