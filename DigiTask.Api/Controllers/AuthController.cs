using DigiTask.Application.Common.Responses;
using DigiTask.Application.Features.Auth.Commands.Login;
using DigiTask.Application.Features.Auth.Commands.RefreshToken;
using MediatR;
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
    }
}
