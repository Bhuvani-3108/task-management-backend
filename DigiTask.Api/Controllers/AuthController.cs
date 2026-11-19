using DigiTask.Application.Common.Responses;
using DigiTask.Application.Features.Auth.Commands.ForgotPassword;
using DigiTask.Application.Features.Auth.Commands.Login;
using DigiTask.Application.Features.Auth.Commands.RefreshToken;
using DigiTask.Application.Features.Auth.Commands.ResetPassword;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigiTask.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController(
        IMediator mediator) : ControllerBase
    {
        private readonly IMediator _mediator = mediator;

     
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] AdminCommand command)
        {
            var result = await _mediator.Send(command);

            return Ok(ApiResponse<object>.SuccessResponse(result,"Login successful"));
        }


        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenCommand command)
        {
            var result = await _mediator.Send(command);

            return Ok(ApiResponse<object>.SuccessResponse(result,"Token refreshed successfully"));
        }

        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordCommand command)
        {
            await _mediator.Send(command);

            return Ok(ApiResponse<object?>.SuccessResponse(null, "Password reset link has been sent to your email."));
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordCommand command)
        {
            await _mediator.Send(command);

            return Ok(ApiResponse<object?>.SuccessResponse(null, "Password has been reset successfully. Please login with your new password."));
        }
    }
}
