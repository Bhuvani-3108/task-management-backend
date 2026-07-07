using DigiTask.Application.Common.Authorization;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DigiTask.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(
            INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet]
        [Permission("View Notification")]

        public async Task<ActionResult<List<NotificationDto>>>
            GetMyNotifications()
        {
            var employeeIdClaim =
                User.FindFirst("EmployeeId")?.Value;

            if (string.IsNullOrEmpty(employeeIdClaim))
                return Unauthorized();

            var employeeId = int.Parse(employeeIdClaim);

            var result =
                await _notificationService
                    .GetNotificationsAsync(employeeId);

            return Ok(result);
        }

        [HttpGet("unread-count")]
        [Permission("View Notification")]

        public async Task<ActionResult<int>>
            GetUnreadCount()
        {
            var employeeIdClaim =
                User.FindFirst("EmployeeId")?.Value;

            if (string.IsNullOrEmpty(employeeIdClaim))
                return Unauthorized();

            var employeeId = int.Parse(employeeIdClaim);

            var result =
                await _notificationService
                    .GetUnreadCountAsync(employeeId);

            return Ok(result);
        }

        [HttpPatch("{id}/read")]
        [Permission("View Notification")]
        public async Task<IActionResult>
            MarkAsRead(int id)
        {
            //await _notificationService
            //    .MarkAsReadAsync(id);
            var employeeId = int.Parse(
    User.FindFirst("EmployeeId")!.Value);

            await _notificationService.MarkAsReadAsync(
                id,
                employeeId);

            return Ok("Notification marked as read");
        }

        [HttpPatch("read-all")]
        [Permission("View Notification")]

        public async Task<IActionResult> MarkAllAsRead()
        {
            var employeeId = int.Parse(
                User.FindFirst("EmployeeId")!.Value);

            await _notificationService
                .MarkAllAsReadAsync(employeeId);

            return Ok("All notifications marked as read");
        }

        [HttpGet("unread")]
        [Permission("View Notification")]

        public async Task<ActionResult<List<NotificationDto>>>
    GetUnreadNotifications()
        {
            var employeeIdClaim =
                User.FindFirst("EmployeeId")?.Value;

            if (string.IsNullOrEmpty(employeeIdClaim))
                return Unauthorized();

            var employeeId = int.Parse(employeeIdClaim);

            var result =
                await _notificationService
                    .GetUnreadNotificationsAsync(employeeId);

            return Ok(result);
        }
    }
}