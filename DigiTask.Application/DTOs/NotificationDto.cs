using DigiTask.Core.Enum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigiTask.Application.DTOs
{
        public class NotificationDto
        {
            public int Id { get; set; }

            public string Message { get; set; } = string.Empty;

            public bool IsRead { get; set; }
            public string Title { get; set; } = string.Empty;

            public NotificationType Type { get; set; }

            public int? RelatedEntityId { get; set; }

        public DateTime CreatedAt { get; set; }
        }
    
}
