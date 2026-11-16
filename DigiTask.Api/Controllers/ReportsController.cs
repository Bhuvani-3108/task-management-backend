using System.Security.Claims;
using DigiTask.Application.Common.Responses;
using DigiTask.Application.DTOs;
using DigiTask.Application.Features.Reports.Queries.GetTaskReport;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigiTask.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly IReportPdfService _pdfService;

        public ReportsController(IMediator mediator, IReportPdfService pdfService)
        {
            _mediator = mediator;
            _pdfService = pdfService;
        }

        private (int currentUserId, RoleType role) GetUserContext()
        {
            var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value;
            var role = !string.IsNullOrEmpty(roleClaim) ? Enum.Parse<RoleType>(roleClaim) : RoleType.Employee;

            int currentUserId = 0;
            if (role != RoleType.SuperAdmin)
            {
                var empIdClaim = User.FindFirst("EmployeeId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(empIdClaim) && int.TryParse(empIdClaim, out int parsedId))
                {
                    currentUserId = parsedId;
                }
            }

            return (currentUserId, role);
        }

        [HttpGet("tasks")]
        public async Task<ActionResult<ApiResponse<TaskReportDto>>> GetTaskReport(
            [FromQuery] DepartmentType? department,
            [FromQuery] int? employeeId,
            [FromQuery] string? filterType = "last-6-months",
            [FromQuery] int? month = null,
            [FromQuery] int? year = null,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            var (currentUserId, role) = GetUserContext();

            var query = new GetTaskReportQuery
            {
                Department = department,
                EmployeeId = employeeId,
                FilterType = filterType,
                Month = month,
                Year = year,
                StartDate = startDate,
                EndDate = endDate,
                CurrentUserId = currentUserId,
                CurrentUserRole = role
            };

            var result = await _mediator.Send(query);

            return Ok(ApiResponse<TaskReportDto>.SuccessResponse(result));
        }

        [HttpGet("pdf")]
        public async Task<IActionResult> GetReportPdf(
            [FromQuery] DepartmentType? department,
            [FromQuery] int? employeeId,
            [FromQuery] string? filterType = "last-6-months",
            [FromQuery] int? month = null,
            [FromQuery] int? year = null,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null,
            [FromQuery] bool download = false)
        {
            var (currentUserId, role) = GetUserContext();

            var query = new GetTaskReportQuery
            {
                Department = department,
                EmployeeId = employeeId,
                FilterType = filterType,
                Month = month,
                Year = year,
                StartDate = startDate,
                EndDate = endDate,
                CurrentUserId = currentUserId,
                CurrentUserRole = role
            };

            var result = await _mediator.Send(query);
            var pdfBytes = _pdfService.GenerateTaskReportPdf(result);

            var cleanLabel = (result.Summary?.FilterLabel ?? "Report").Replace(" ", "_").Replace("-", "_");
            var fileName = $"DigiTask_Report_{cleanLabel}_{DateTime.UtcNow:yyyyMMdd}.pdf";

            if (download)
            {
                return File(pdfBytes, "application/pdf", fileName);
            }

            Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
            return File(pdfBytes, "application/pdf");
        }

        [HttpGet("download-pdf")]
        public async Task<IActionResult> DownloadReportPdf(
            [FromQuery] DepartmentType? department,
            [FromQuery] int? employeeId,
            [FromQuery] string? filterType = "last-6-months",
            [FromQuery] int? month = null,
            [FromQuery] int? year = null,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            return await GetReportPdf(department, employeeId, filterType, month, year, startDate, endDate, download: true);
        }

        [HttpGet("view")]
        public async Task<IActionResult> ViewReportHtml(
            [FromQuery] DepartmentType? department,
            [FromQuery] int? employeeId,
            [FromQuery] string? filterType = "last-6-months",
            [FromQuery] int? month = null,
            [FromQuery] int? year = null,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            var (currentUserId, role) = GetUserContext();

            var query = new GetTaskReportQuery
            {
                Department = department,
                EmployeeId = employeeId,
                FilterType = filterType,
                Month = month,
                Year = year,
                StartDate = startDate,
                EndDate = endDate,
                CurrentUserId = currentUserId,
                CurrentUserRole = role
            };

            var result = await _mediator.Send(query);
            var html = _pdfService.GenerateTaskReportHtml(result);

            return Content(html, "text/html", System.Text.Encoding.UTF8);
        }
    }
}
