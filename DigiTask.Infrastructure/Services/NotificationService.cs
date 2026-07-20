using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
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
        int userId,
        RoleType role,
        string title,
        string message,
        NotificationType type,
        int? relatedEntityId)
    {
        var notification = new NotificationEntity
        {
            UserId = userId,
            UserRole = role,
            Title = title,
            Message = message,
            Type = type,
            RelatedEntityId = relatedEntityId,
            IsRead = false,
            CreatedAt = _dateTimeProvider.Now
        };

        _context.Notifications.Add(notification);

        await _context.SaveChangesAsync();


        var dto = new NotificationDto
        {
            Id = notification.Id,
            Title = notification.Title,
            Message = notification.Message,
            Type = notification.Type,
            RelatedEntityId = notification.RelatedEntityId,
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt
        };

        await _hubContext.Clients
            .Group($"{role}_{userId}")
            .SendAsync("ReceiveNotification", dto);
    }


    public async Task<List<NotificationDto>>
        GetNotificationsAsync(
            int userId,
            RoleType role)
    {
        return await _context.Notifications
            .Where(x =>
                x.UserId == userId &&
                x.UserRole == role)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new NotificationDto
            {
                Id = x.Id,
                Title = x.Title,
                Message = x.Message,
                Type = x.Type,
                RelatedEntityId = x.RelatedEntityId,
                IsRead = x.IsRead,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();
    }


    public async Task<int>
        GetUnreadCountAsync(
            int userId,
            RoleType role)
    {
        return await _context.Notifications
            .CountAsync(x =>
                x.UserId == userId &&
                x.UserRole == role &&
                !x.IsRead);
    }


    public async Task MarkAsReadAsync(
        int notificationId,
        int userId,
        RoleType role)
    {
        var notification =
            await _context.Notifications
                .FirstOrDefaultAsync(x =>
                    x.Id == notificationId &&
                    x.UserId == userId &&
                    x.UserRole == role);


        if (notification == null)
            throw new KeyNotFoundException();


        notification.IsRead = true;

        await _context.SaveChangesAsync();
    }


    public async Task MarkAllAsReadAsync(
        int userId,
        RoleType role)
    {
        var notifications =
            await _context.Notifications
            .Where(x =>
                x.UserId == userId &&
                x.UserRole == role &&
                !x.IsRead)
            .ToListAsync();


        foreach (var notification in notifications)
        {
            notification.IsRead = true;
        }


        await _context.SaveChangesAsync();
    }


    public async Task<List<NotificationDto>>
        GetUnreadNotificationsAsync(
            int userId,
            RoleType role)
    {
        return await _context.Notifications
            .Where(x =>
                x.UserId == userId &&
                x.UserRole == role &&
                !x.IsRead)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new NotificationDto
            {
                Id = x.Id,
                Message = x.Message,
                Title = x.Title,
                Type = x.Type,
                RelatedEntityId = x.RelatedEntityId,
                IsRead = x.IsRead,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync();
    }
}