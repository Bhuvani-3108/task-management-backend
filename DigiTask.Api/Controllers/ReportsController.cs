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

        private (int currentUserId, string currentUserEmail, RoleType role) GetUserContext()
        {
            var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value
                ?? User.FindFirst("role")?.Value
                ?? User.FindFirst("http://schemas.microsoft.com/ws/2008/06/identity/claims/role")?.Value;

            RoleType role = RoleType.Employee;
            if (!string.IsNullOrEmpty(roleClaim))
            {
                if (int.TryParse(roleClaim, out int roleNum) && Enum.IsDefined(typeof(RoleType), roleNum))
                {
                    role = (RoleType)roleNum;
                }
                else if (Enum.TryParse<RoleType>(roleClaim, true, out var parsedRole))
                {
                    role = parsedRole;
                }
            }

            int currentUserId = 0;
            if (role != RoleType.SuperAdmin)
            {
                var empIdClaim = User.FindFirst("EmployeeId")?.Value
                    ?? User.FindFirst("employeeId")?.Value
                    ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value
                    ?? User.FindFirst("sub")?.Value
                    ?? User.FindFirst("id")?.Value
                    ?? User.FindFirst("Id")?.Value;

                if (!string.IsNullOrEmpty(empIdClaim) && int.TryParse(empIdClaim, out int parsedId))
                {
                    currentUserId = parsedId;
                }
            }

            var emailClaim = User.FindFirst(ClaimTypes.Email)?.Value
                ?? User.FindFirst("email")?.Value
                ?? User.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")?.Value;

            return (currentUserId, emailClaim ?? string.Empty, role);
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
            var (currentUserId, currentUserEmail, role) = GetUserContext();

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
                CurrentUserEmail = currentUserEmail,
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
            var (currentUserId, currentUserEmail, role) = GetUserContext();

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
                CurrentUserEmail = currentUserEmail,
                CurrentUserRole = role
            };

            var result = await _mediator.Send(query);
            if (result.EmployeeReports.Count == 0)
            {
                return NotFound("No employee performance data was found for the requested period.");
            }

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

        [HttpGet("download-all-employees-summary-pdf")]
        public async Task<IActionResult> DownloadAllEmployeesSummaryPdf(
            [FromQuery] string? filterType = "last-6-months",
            [FromQuery] int? month = null,
            [FromQuery] int? year = null,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            var (currentUserId, currentUserEmail, role) = GetUserContext();
            if (role != RoleType.SuperAdmin)
            {
                return Forbid();
            }

            var query = new GetTaskReportQuery
            {
                FilterType = filterType,
                Month = month,
                Year = year,
                StartDate = startDate,
                EndDate = endDate,
                CurrentUserId = currentUserId,
                CurrentUserEmail = currentUserEmail,
                CurrentUserRole = role
            };

            var result = await _mediator.Send(query);
            if (result.EmployeeReports.Count == 0)
            {
                return NotFound("No employee performance data was found for the requested period.");
            }

            var pdfBytes = _pdfService.GenerateAllEmployeesSummaryPdf(result);
            var cleanLabel = (result.Summary?.FilterLabel ?? "Report").Replace(" ", "_").Replace("-", "_");
            var fileName = $"DigiTask_All_Employees_Summary_{cleanLabel}_{DateTime.UtcNow:yyyyMMdd}.pdf";

            return File(pdfBytes, "application/pdf", fileName);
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
            var (currentUserId, currentUserEmail, role) = GetUserContext();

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
                CurrentUserEmail = currentUserEmail,
                CurrentUserRole = role
            };

            var result = await _mediator.Send(query);
            if (result.EmployeeReports.Count == 0)
            {
                return NotFound("No employee performance data was found for the requested period.");
            }

            var html = _pdfService.GenerateTaskReportHtml(result);

            return Content(html, "text/html", System.Text.Encoding.UTF8);
        }
    }
}
