using DigiTask.Application.Features.Auth.DTOs;
using MediatR;

namespace DigiTask.Application.Features.Auth.Commands.Login
{
    public class AdminCommand : IRequest<AuthResponseDto>
    {
        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }
}