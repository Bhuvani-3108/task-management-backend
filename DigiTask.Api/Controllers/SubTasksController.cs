using DigiTask.Application.Common.Authorization;
using DigiTask.Application.Common.Models;
using DigiTask.Application.Common.Responses;
using DigiTask.Application.DTOs;
using DigiTask.Application.Features.SubTasks.Commands.CreateSubTask;
using DigiTask.Application.Features.SubTasks.Commands.DeleteSubTask;
using DigiTask.Application.Features.SubTasks.Commands.UpdateSubTask;
using DigiTask.Application.Features.SubTasks.Commands.UpdateSubTaskStatus;
using DigiTask.Application.Features.SubTasks.Queries.GetAllSubTasks;
using DigiTask.Application.Features.SubTasks.Queries.GetSubTaskById;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DigiTask.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SubTasksController : ControllerBase
    {
        private readonly IMediator _mediator;

        public SubTasksController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        [Permission("Create Task")]

        public async Task<ActionResult<ApiResponse<SubTaskDto>>> CreateSubTask(
            [FromBody] CreateSubTaskCommand command)
        {
            var result =
                await _mediator.Send(command);

            return Ok(
                ApiResponse<SubTaskDto>.SuccessResponse(
                    result,
                    "Sub task created successfully"));
        }

        [HttpPut("{id}")]
        [Permission("Edit Task")]

        public async Task<ActionResult<ApiResponse<SubTaskDto>>> UpdateSubTask(

            int id,
            [FromBody] UpdateSubTaskCommand command)
        {
            command.Id = id;

            var result =
                await _mediator.Send(command);

            return Ok(
                ApiResponse<SubTaskDto>.SuccessResponse(
                    result,
                    "Sub task updated successfully"));
        }

        [HttpPatch("{id}/status")]
        [Permission("Edit Task")]

        public async Task<ActionResult<ApiResponse<bool>>> UpdateStatus(
            int id,
            [FromBody] UpdateSubTaskStatusCommand command)
        {
            command.Id = id;

            var result =
                await _mediator.Send(command);

            return Ok(
                ApiResponse<bool>.SuccessResponse(
                    result,
                    "Sub task status updated successfully"));
        }
        [HttpDelete("{id}")]
        [Permission("Delete Task")]

        public async Task<ActionResult<ApiResponse<bool>>> DeleteSubTask(int id)
        {
            var result = await _mediator.Send(
                new DeleteSubTaskCommand
                {
                    Id = id
                });

            return Ok(
                ApiResponse<bool>.SuccessResponse(
                    result,
                    "Sub task deleted successfully"));
        }

        [HttpGet("{id}")]
        [Permission("View Task")]
        public async Task<ActionResult<ApiResponse<SubTaskDto>>> GetSubTaskById(int id)

        {
            var result =
                await _mediator.Send(
                    new GetSubTaskByIdQuery
                    {
                        Id = id
                    });

            return Ok(
                ApiResponse<SubTaskDto>.SuccessResponse(
                    result,
                    "Sub task retrieved successfully"));
        }

        [HttpGet]
        [Permission("View Task")]
        public async Task<ActionResult<ApiResponse<List<SubTaskDto>>>> GetAllSubTasks()
        {
            var result =
                await _mediator.Send(
                    new GetAllSubTasksQuery());

            return Ok(
                ApiResponse<List<SubTaskDto>>
                    .SuccessResponse(
                        result,
                        "Sub tasks retrieved successfully"));
        }
    }

}