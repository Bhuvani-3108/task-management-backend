using System;
using DigiTask.Core.Enum;

namespace DigiTask.Application.Features.Auth.DTOs
{
    public class AuthResponseDto
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public RoleType Role { get; set; } 
        public string Email { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;

        public long Id { get; set; }
    }
}

