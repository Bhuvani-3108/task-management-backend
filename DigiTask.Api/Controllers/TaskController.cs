
using DigiTask.Application.Common.Authorization;
using DigiTask.Application.Common.Models;
using DigiTask.Application.Common.Responses;
using DigiTask.Application.DTOs;
using DigiTask.Application.Features.Tasks.Commands.CreateTask;
using DigiTask.Application.Features.Tasks.Commands.DeleteTask;
using DigiTask.Application.Features.Tasks.Commands.UpdateTask;
using DigiTask.Application.Features.Tasks.Commands.UpdateTaskStatus;
using DigiTask.Application.Features.Tasks.Queries.GetTaskById;
using DigiTask.Application.Features.Tasks.Queries.GetTasks;
using DigiTask.Application.Features.Tasks.Queries.GetTasksWithSubTasks;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace DigiTask.API.Controllers
{
    [ApiController]
    [Route("api/tasks")]
    [Authorize]
    public class TaskController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUserService;

        public TaskController(
            IMediator mediator,
            ICurrentUserService currentUserService)
        {
            _mediator = mediator;
            _currentUserService = currentUserService;
        }

        [HttpPost]
        [Permission("Create Task")]
        public async Task<ActionResult<ApiResponse<TaskDto>>> CreateTask(
            [FromForm] CreateTaskCommand command)
        {
            command.AssignedById = _currentUserService.UserId;
            command.AssignedByRole = _currentUserService.Role;

            var result = await _mediator.Send(command);

            return Ok(
                ApiResponse<TaskDto>.SuccessResponse(
                    result,
                    "Task created successfully"));
        }

        [HttpGet]
        [Permission("View Task")]

        public async Task<ActionResult<ApiResponse<PagedResult<TaskDto>>>> GetAllTasks(
            [FromQuery] GetTasksQuery query)
        {
            var result = await _mediator.Send(query);

            return Ok(
                ApiResponse<PagedResult<TaskDto>>.SuccessResponse(
                    result));
        }

        [HttpGet("{id}")]
        [Permission("View Task")]

        public async Task<ActionResult<ApiResponse<TaskDto>>> GetTaskById(int id)
           
        {
            var result = await _mediator.Send(
                new GetTaskByIdQuery { Id = id });


            return Ok(
                ApiResponse<TaskDto>.SuccessResponse(
                    result,
                    "Task fetched successfully"));
        }


        [HttpPut("{id}")]
        [Permission("Edit Task")]
        public async Task<ActionResult<ApiResponse<TaskDto>>> UpdateTask(
            int id,
            [FromForm] UpdateTaskCommand command)
        {
            command.Id = id;
            command.UpdatedById = _currentUserService.UserId;
            command.UpdatedByRole = _currentUserService.Role;

            var result = await _mediator.Send(command);

            return Ok(
                ApiResponse<TaskDto>.SuccessResponse(
                    result,
                    "Task updated successfully"));
        }


        [HttpDelete("{id}")]
        [Permission("Delete Task")]

        public async Task<ActionResult<ApiResponse<bool>>> DeleteTask(int id)
        {
            var result = await _mediator.Send(
                new DeleteTaskCommand
                {
                    Id = id
                });

            return Ok(
                ApiResponse<bool>.SuccessResponse(
                    result,
                    "Task deleted successfully"));
        }

        [HttpPatch("{id}/status")]
        [Permission("Edit Task")]

        public async Task<ActionResult<ApiResponse<bool>>> UpdateStatus(
        int id,
        TaskStatusType status)
        {
            var command = new UpdateTaskStatusCommand
            {
                TaskId = id,
                Status = status
            };

            var result = await _mediator.Send(command);

            return Ok(
                ApiResponse<bool>.SuccessResponse(
                    result,
                    "Task status updated successfully"));
        }


        [HttpGet("with-subtasks")]
        [Permission("View Task")]

        public async Task<ActionResult<ApiResponse<PagedResult<TaskWithSubTasksDto>>>> GetTasksWithSubTasks(
            [FromQuery] GetTasksWithSubTasksQuery? query = null)
        {
            var result = await _mediator.Send(query ?? new GetTasksWithSubTasksQuery());

            return Ok(result);
        }
    }
}