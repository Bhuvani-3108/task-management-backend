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
            [FromQuery] PerformanceFilterType filterType = PerformanceFilterType.Monthly,
            [FromQuery] int? month = null,
            [FromQuery] int? year = null)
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
                FilterType = filterType,
                Month = month,
                Year = year
            });

        return Ok(ApiResponse<List<EmployeePerformanceDto>>
            .SuccessResponse(result));
    }

        [HttpGet("performance-filters")]
        [Permission("View Dashboard")]
        public ActionResult<ApiResponse<List<object>>> GetPerformanceFilters()
        {
            var filters = new List<object>
            {
                new { label = "Today", value = "Today" },
                new { label = "This Week", value = "Weekly" },
                new { label = "Month", value = "Monthly" },
                new { label = "January", value = "January", month = 1 },
                new { label = "February", value = "February", month = 2 },
                new { label = "March", value = "March", month = 3 },
                new { label = "April", value = "April", month = 4 },
                new { label = "May", value = "May", month = 5 },
                new { label = "June", value = "June", month = 6 },
                new { label = "July", value = "July", month = 7 },
                new { label = "August", value = "August", month = 8 },
                new { label = "September", value = "September", month = 9 },
                new { label = "October", value = "October", month = 10 },
                new { label = "November", value = "November", month = 11 },
                new { label = "December", value = "December", month = 12 }
            };

            return Ok(ApiResponse<List<object>>.SuccessResponse(filters));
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