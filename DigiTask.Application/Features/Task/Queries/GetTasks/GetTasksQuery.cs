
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
        public DepartmentType? Department { get; set; }
        public bool AssignedToMe { get; set; }

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class GetTasksQueryHandler
        : IRequestHandler<GetTasksQuery, PagedResult<TaskDto>>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly ICurrentUserService _currentUserService;
        private readonly IUserDisplayService _userDisplayService;
        //private readonly IHttpContextAccessor _httpContextAccessor;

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
                    userId);

            //var result = items.Select(task => new TaskDto
            //{
            //    Id = task.Id,
            //    TaskName = task.TaskName,
            //    Department = task.Department,
            //    AssignedToId = task.AssignedToId,
            //    AssignedToName = task.AssignedTo.FirstName + " " + task.AssignedTo.LastName,
            //    AssignedById = task.AssignedById,
            //    AssignedByName = task.AssignedBy.FirstName + " " + task.AssignedBy.LastName,
            //    Deadline = task.Deadline,
            //    Priority = task.Priority,
            //    Description = task.Description,
            //    Status = task.Status,
            //    CreatedAt = task.CreatedAt,
            //    StartedAt = task.StartedAt,
            //    CompletedAt = task.CompletedAt,
            //    //WorkedHours = task.WorkedHours
            //    //            WorkedHours = task.WorkedHours.HasValue
            //    //? Math.Round(task.WorkedHours.Value, 2)
            //    //: null,


            //    WorkedTime =
            //        task.StartedAt.HasValue &&
            //        task.CompletedAt.HasValue
            //            ? (task.CompletedAt.Value - task.StartedAt.Value)
            //                .ToString(@"hh\:mm\:ss")
            //            : null}).ToList();


            var result = new List<TaskDto>();

            foreach (var task in items)
            {
                result.Add(new TaskDto
                {
                    Id = task.Id,
                    TaskName = task.TaskName,
                    Department = task.Department,

                    AssignedToId = task.AssignedToId,
                    AssignedToName =
                        $"{task.AssignedTo.FirstName} {task.AssignedTo.LastName}",

                    AssignedById = task.AssignedById,
                    AssignedByName =
                        await _userDisplayService.GetUserDisplayName(
                            task.AssignedById,
                            task.AssignedByRole),

                    Deadline = task.Deadline,
                    Priority = task.Priority,
                    Description = task.Description,
                    Status = task.Status,
                    CreatedAt = task.CreatedAt,
                    StartedAt = task.StartedAt,
                    CompletedAt = task.CompletedAt,

                    WorkedTime =
                        task.StartedAt.HasValue &&
                        task.CompletedAt.HasValue
                            ? (task.CompletedAt.Value - task.StartedAt.Value)
                                .ToString(@"hh\:mm\:ss")
                            : null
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