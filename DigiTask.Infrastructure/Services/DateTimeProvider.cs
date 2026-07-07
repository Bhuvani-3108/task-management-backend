using System;
using DigiTask.Application.Interfaces;

namespace DigiTask.Infrastructure.Services
{
    public class DateTimeProvider : IDateTimeProvider
    {
        public DateTime Now
        {
            get
            {
                var istZone = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, istZone);
            }
        }

        public DateTime UtcNow => DateTime.UtcNow;
    }
}
