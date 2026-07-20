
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

			return Ok("Notification marked as read");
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

			return Ok("All notifications marked as read");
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
	}
}
