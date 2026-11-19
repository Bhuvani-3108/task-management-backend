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
            [FromQuery] int? employeeId = null,
            [FromQuery] PerformanceFilterType filterType = PerformanceFilterType.Monthly,
            [FromQuery] int? month = null,
            [FromQuery] int? year = null,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] string? period = null)
        {
            var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value ?? User.FindFirst("role")?.Value;
            var role = !string.IsNullOrEmpty(roleClaim) && Enum.TryParse<RoleType>(roleClaim, true, out var parsedRole)
                ? parsedRole
                : RoleType.Employee;

            int currentUserId = 0;
            if (role != RoleType.SuperAdmin)
            {
                var empIdClaim = User.FindFirst("EmployeeId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(empIdClaim) && int.TryParse(empIdClaim, out int parsedId))
                {
                    currentUserId = parsedId;
                }
            }

            var result = await _mediator.Send(
                new GetEmployeePerformanceQuery
                {
                    CurrentUserId = currentUserId,
                    CurrentUserRole = role,
                    Department = department,
                    TargetEmployeeId = employeeId,
                    FilterType = filterType,
                    Month = month,
                    Year = year,
                    StartDate = startDate,
                    EndDate = endDate,
                    Period = period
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
                new { label = "Custom Range", value = "Custom", period = "custom" },
                new { label = "This Month", value = "Monthly", period = "this_month" },
                new { label = "Previous Month", value = "PrevMonth", period = "prev_month" },
                new { label = "Last 6 Months", value = "Last6Months", period = "last_6_months" },
                new { label = "Year Wise", value = "YearWise", period = "year_wise" },
                new { label = "This Week", value = "Weekly", period = "this_week" },
                new { label = "Today", value = "Today", period = "today" },
                new { label = "All Time", value = "All", period = "all" },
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
            var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value ?? User.FindFirst("role")?.Value;
            var role = !string.IsNullOrEmpty(roleClaim) && Enum.TryParse<RoleType>(roleClaim, true, out var parsedRole)
                ? parsedRole
                : RoleType.Employee;

            int employeeId = 0;

            if (role != RoleType.SuperAdmin)
            {
                var empIdClaim = User.FindFirst("EmployeeId")?.Value 
                    ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
                    ?? User.FindFirst("sub")?.Value;

                if (!string.IsNullOrEmpty(empIdClaim) && int.TryParse(empIdClaim, out int parsedId))
                {
                    employeeId = parsedId;
                }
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