using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Infrastructure.Data;
using DigiTask.Infrastructure.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _context;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public NotificationService(
        ApplicationDbContext context,
        IHubContext<NotificationHub> hubContext,
        IDateTimeProvider dateTimeProvider)
    {
        _context = context;
        _hubContext = hubContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task SendNotificationAsync(
        int employeeId,
        string message)
    {
        var notification = new NotificationEntity
        {
            EmployeeId = employeeId,
            Message = message,
            IsRead = false,
            CreatedAt = _dateTimeProvider.Now
        };

        _context.Notifications.Add(notification);

        await _context.SaveChangesAsync();

        var dto = new NotificationDto
        {
            Id = notification.Id,
            Message = notification.Message,
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt
        };

        await _hubContext.Clients.User(employeeId.ToString())
            .SendAsync("ReceiveNotification", dto);
    }

    public async Task<List<NotificationDto>>
        GetNotificationsAsync(int employeeId)
    {
        return await _context.Notifications
            .Where(x => x.EmployeeId == employeeId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new NotificationDto
            {
                Id = x.Id,
                Message = x.Message,
                IsRead = x.IsRead,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<int>
        GetUnreadCountAsync(int employeeId)
    {
        return await _context.Notifications
            .CountAsync(x =>
                x.EmployeeId == employeeId &&
                !x.IsRead);
    }

    public async Task MarkAsReadAsync(
    int notificationId,
    int employeeId)
    {
        var notification =
            await _context.Notifications
                .FirstOrDefaultAsync(x =>
                    x.Id == notificationId &&
                    x.EmployeeId == employeeId);

        if (notification == null)
            throw new KeyNotFoundException();

        notification.IsRead = true;

        await _context.SaveChangesAsync();
    }

    public async Task MarkAllAsReadAsync(int employeeId)
    {
        var notifications = await _context.Notifications
            .Where(x => x.EmployeeId == employeeId && !x.IsRead)
            .ToListAsync();

        foreach (var notification in notifications)
        {
            notification.IsRead = true;
        }

        await _context.SaveChangesAsync();
    }

    public async Task<List<NotificationDto>>
    GetUnreadNotificationsAsync(int employeeId)
    {
        return await _context.Notifications
            .Where(x =>
                x.EmployeeId == employeeId &&
                !x.IsRead)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new NotificationDto
            {
                Id = x.Id,
                Message = x.Message,
                IsRead = x.IsRead,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();
    }
}