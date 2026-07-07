using DigiTask.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigiTask.Application.Interfaces
{
    public interface INotificationService
    {
        Task SendNotificationAsync(
            int employeeId,
            string message);

        Task<List<NotificationDto>>
            GetNotificationsAsync(int employeeId);

        Task<int>
            GetUnreadCountAsync(int employeeId);

        //Task MarkAsReadAsync(int notificationId);
        Task MarkAsReadAsync(
    int notificationId,
    int employeeId);

        Task MarkAllAsReadAsync(int employeeId);
        Task<List<NotificationDto>> GetUnreadNotificationsAsync(int employeeId);
    }
}
