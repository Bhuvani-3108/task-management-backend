using DigiTask.Application.Features.Auth.DTOs;
using MediatR;

namespace DigiTask.Application.Features.Auth.Commands.RefreshToken
{
    public class RefreshTokenCommand : IRequest<AuthResponseDto>
    {
        public string RefreshToken { get; set; } = string.Empty;
    }
}