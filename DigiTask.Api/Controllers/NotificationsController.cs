
using DigiTask.Application.Common.Authorization;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigiTask.Api.Controllers
{
	[ApiController]
	[Route("api/[controller]")]
	[Authorize]
	public class NotificationsController : ControllerBase
	{
		private readonly INotificationService _notificationService;
		private readonly ICurrentUserService _currentUserService;


		public NotificationsController(
			INotificationService notificationService,
			ICurrentUserService currentUserService)
		{
			_notificationService = notificationService;
			_currentUserService = currentUserService;
		}


		[HttpGet]
		[Permission("View Notification")]
		public async Task<ActionResult<List<NotificationDto>>>
			GetMyNotifications()
		{
			var result =
				await _notificationService
					.GetNotificationsAsync(
						_currentUserService.UserId,
						_currentUserService.Role);

			return Ok(result);
		}



		[HttpGet("unread-count")]
		[Permission("View Notification")]
		public async Task<ActionResult<int>>
			GetUnreadCount()
		{
			var result =
				await _notificationService
					.GetUnreadCountAsync(
						_currentUserService.UserId,
						_currentUserService.Role);

			return Ok(result);
		}



		[HttpPatch("{id}/read")]
		[Permission("View Notification")]
		public async Task<IActionResult>
			MarkAsRead(int id)
		{
			await _notificationService
				.MarkAsReadAsync(
					id,
					_currentUserService.UserId,
					_currentUserService.Role);

            return Ok(new
            {
                message = "Notification marked as read"
            });
        }



		[HttpPatch("read-all")]
		[Permission("View Notification")]
		public async Task<IActionResult>
			MarkAllAsRead()
		{
			await _notificationService
				.MarkAllAsReadAsync(
					_currentUserService.UserId,
					_currentUserService.Role);

            return Ok(new
            {
                message = "All notifications marked as read"
            });
        }



		[HttpGet("unread")]
		[Permission("View Notification")]
		public async Task<ActionResult<List<NotificationDto>>>
			GetUnreadNotifications()
		{
			var result =
				await _notificationService
					.GetUnreadNotificationsAsync(
						_currentUserService.UserId,
						_currentUserService.Role);

			return Ok(result);
		}


        [HttpPatch("{id}/clear")]
        [Permission("View Notification")]
        public async Task<IActionResult>
    ClearNotification(int id)
        {
            await _notificationService
                .ClearNotificationAsync(
                    id,
                    _currentUserService.UserId,
                    _currentUserService.Role);

            return Ok(new
            {
                message = "Notification cleared"
            });
        }

        [HttpPatch("clear-all")]
        [Permission("View Notification")]
        public async Task<IActionResult>
    ClearAllNotifications()
        {
            await _notificationService
                .ClearAllNotificationsAsync(
                    _currentUserService.UserId,
                    _currentUserService.Role);

            return Ok(new
            {
                message = "All notifications cleared"
            });
        }


        [HttpGet("clear-inbox")]
        [Permission("View Notification")]
        public async Task<ActionResult<List<NotificationDto>>>
    GetClearedNotifications()
        {
            var result =
                await _notificationService
                    .GetClearedNotificationsAsync(
                        _currentUserService.UserId,
                        _currentUserService.Role);

            return Ok(result);
        }
    }
}
