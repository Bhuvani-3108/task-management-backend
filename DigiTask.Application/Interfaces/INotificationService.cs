
using DigiTask.Application.DTOs;
using DigiTask.Core.Enum;

namespace DigiTask.Application.Interfaces
{
    public interface INotificationService
    {
        Task SendNotificationAsync(
            int userId,
            RoleType role,
            string title,
            string message,
            NotificationType type,
            int? relatedEntityId);


        Task<List<NotificationDto>>
            GetNotificationsAsync(
                int userId,
                RoleType role);


        Task<int>
            GetUnreadCountAsync(
                int userId,
                RoleType role);


        Task MarkAsReadAsync(
            int notificationId,
            int userId,
            RoleType role);


        Task MarkAllAsReadAsync(
            int userId,
            RoleType role);


        Task<List<NotificationDto>>
            GetUnreadNotificationsAsync(
                int userId,
                RoleType role);

        Task ClearNotificationAsync(
            int notificationId,
            int userId,
            RoleType role);

        Task ClearAllNotificationsAsync(
                int userId,
                RoleType role);


        Task<List<NotificationDto>>
            GetClearedNotificationsAsync(
                int userId,
                RoleType role);
    }


}