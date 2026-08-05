using DigiTask.Application.Common.Authorization;
using DigiTask.Application.Common.Models;
using DigiTask.Application.Common.Responses;
using DigiTask.Application.DTOs;
using DigiTask.Application.Features.Dashboard.Queries.GetDashboardSummary;
using DigiTask.Application.Features.Dashboard.Queries.GetPerformance;
using DigiTask.Application.Features.Dashboard.Queries.GetRecentTasks;
using DigiTask.Application.Features.Dashboard.Queries.GetTaskStatusOverview;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;


namespace DigiTask.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DashboardController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("summary")]
        [Permission("View Dashboard")]
        public async Task<ActionResult<ApiResponse<DashboardSummaryDto>>> GetSummary()
        {
            var result = await _mediator.Send(
                new GetDashboardSummaryQuery());

            return Ok(
                ApiResponse<DashboardSummaryDto>
                .SuccessResponse(result));
        }


        [HttpGet("task-status")]
        [Permission("View Dashboard")]
        public async Task<ActionResult<ApiResponse<TaskStatusOverviewDto>>> GetTaskStatusOverview()
        {
            var result = await _mediator.Send(
                new GetTaskStatusOverviewQuery());

            return Ok(
                ApiResponse<TaskStatusOverviewDto>
                    .SuccessResponse(result));
        }
        [HttpGet("performance")]
        [Permission("View Dashboard")]
        public async Task<ActionResult<ApiResponse<List<EmployeePerformanceDto>>>> GetPerformance(
            [FromQuery] DepartmentType? department,
            [FromQuery] PerformanceFilterType filterType = PerformanceFilterType.Monthly)
    {
        var role = Enum.Parse<RoleType>(
            User.FindFirst(ClaimTypes.Role)!.Value);

        int employeeId = 0;

        if (role == RoleType.SuperAdmin)
        {
            employeeId = 0;
        }
        else
        {
            employeeId = int.Parse(
                User.FindFirst("EmployeeId")!.Value);
        }

        var result = await _mediator.Send(
            new GetEmployeePerformanceQuery
            {
                EmployeeId = employeeId,
                Role = role,
                Department = department,
                FilterType = filterType
            });

        return Ok(ApiResponse<List<EmployeePerformanceDto>>
            .SuccessResponse(result));
    }

        [HttpGet("recent-tasks")]
        [Permission("View Dashboard")]
        public async Task<ActionResult<ApiResponse<List<RecentTaskDto>>>> GetRecentTasks(
    [FromQuery] DepartmentType? department,
    [FromQuery] int? assigneeId)
        {
            var role = Enum.Parse<RoleType>(
                User.FindFirst(ClaimTypes.Role)!.Value);

            int employeeId = 0;

            if (role == RoleType.SuperAdmin)
            {
                employeeId = 0;
            }
            else
            {
                employeeId = int.Parse(
                    User.FindFirst("EmployeeId")!.Value);
            }

            var result = await _mediator.Send(
             new GetRecentTasksQuery
             {
                 EmployeeId = employeeId,
                 Role = role,
                 Department = department,
                 AssigneeId = assigneeId
             });

            return Ok(ApiResponse<List<RecentTaskDto>>
                .SuccessResponse(result));
        }
    }
}