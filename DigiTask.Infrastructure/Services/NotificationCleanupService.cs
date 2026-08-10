using DigiTask.Application.Interfaces;
using DigiTask.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DigiTask.Infrastructure.Services
{
    public class NotificationCleanupService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<NotificationCleanupService> _logger;
        private readonly IDateTimeProvider _dateTimeProvider;

        public NotificationCleanupService(
            IServiceScopeFactory scopeFactory,
            ILogger<NotificationCleanupService> logger,
            IDateTimeProvider dateTimeProvider)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _dateTimeProvider = dateTimeProvider;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            _logger.LogInformation(
    "Notification cleanup service is running.");
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope =
                        _scopeFactory.CreateScope();

                    var context =
                        scope.ServiceProvider
                            .GetRequiredService<ApplicationDbContext>();

                    var expiryDate = _dateTimeProvider.Now.AddDays(-30);
                    var notifications =
                        await context.Notifications
                            .Where(x =>
                                x.IsCleared &&
                                x.ClearedAt != null &&
                                x.ClearedAt <= expiryDate)
                            .ToListAsync(stoppingToken);


                    _logger.LogInformation(
                        "Current time: {Now}",
                        _dateTimeProvider.Now);

                    _logger.LogInformation(
                        "Expiry time: {ExpiryDate}",
                        expiryDate);

                    _logger.LogInformation(
                        "Expired notifications found: {Count}",
                        notifications.Count);

                    if (notifications.Count > 0)
                    {
                        context.Notifications
                            .RemoveRange(notifications);

                        await context.SaveChangesAsync(
                            stoppingToken);

                        _logger.LogInformation(
                            "Deleted {Count} expired notifications.",
                            notifications.Count);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Error while cleaning expired notifications.");
                }

                await Task.Delay(
                    TimeSpan.FromHours(24),
                    stoppingToken);
            }
        }


    }
}