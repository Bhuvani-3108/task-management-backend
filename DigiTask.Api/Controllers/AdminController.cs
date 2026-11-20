using DigiTask.Application.Common.Authorization;
using DigiTask.Application.Common.Responses;
using DigiTask.Application.DTOs;
using DigiTask.Application.Features.Admins.Commands.CreateManagement;
using DigiTask.Application.Features.Admins.Commands.DeleteManagement;
using DigiTask.Application.Features.Admins.Commands.UpdateAdminProfile;
using DigiTask.Application.Features.Admins.Queries.GetAdminProfile;
using DigiTask.Application.Features.Admins.Queries.GetManagementUsers;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DigiTask.API.Controllers
{
    [ApiController]
    [Route("api/admins")]
    [Authorize]
    public class AdminController(IMediator mediator) : ControllerBase
    {
        private readonly IMediator _mediator = mediator;

        [HttpPost("management")]
        [Authorize(Roles = nameof(RoleType.SuperAdmin) + "," + nameof(RoleType.Management))]
        public async Task<ActionResult<ApiResponse<AdminProfileDto>>> CreateManagement(
            [FromBody] CreateManagementCommand command)
        {
            var result = await _mediator.Send(command);
            return Ok(ApiResponse<AdminProfileDto>.SuccessResponse(
                result,
                "Management profile created successfully"));
        }

        [HttpGet("management")]
        [Authorize(Roles = nameof(RoleType.SuperAdmin) + "," + nameof(RoleType.Management))]
        public async Task<ActionResult<ApiResponse<List<AdminProfileDto>>>> GetManagementUsers()
        {
            var result = await _mediator.Send(new GetManagementUsersQuery());
            return Ok(ApiResponse<List<AdminProfileDto>>.SuccessResponse(
                result,
                "Management profiles fetched successfully"));
        }

        [HttpPut("management/{id:int}")]
        [Authorize(Roles = nameof(RoleType.SuperAdmin) + "," + nameof(RoleType.Management))]
        public async Task<ActionResult<ApiResponse<AdminProfileDto>>> UpdateManagement(
            int id,
            [FromForm] UpdateAdminProfileCommand command)
        {
            command.Id = id;
            command.ManagementOnly = true;
            var result = await _mediator.Send(command);
            return Ok(ApiResponse<AdminProfileDto>.SuccessResponse(
                result,
                "Management profile updated successfully"));
        }

        [HttpDelete("management/{id:int}")]
        [Authorize(Roles = nameof(RoleType.SuperAdmin) + "," + nameof(RoleType.Management))]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteManagement(int id)
        {
            var result = await _mediator.Send(new DeleteManagementCommand { Id = id });
            return Ok(ApiResponse<bool>.SuccessResponse(
                result,
                "Management profile deleted successfully"));
        }

        [HttpGet("me")]
        [Permission("Manage Profile")]
        public async Task<ActionResult<ApiResponse<AdminProfileDto>>> GetMyProfile()
        {
            var adminId = User.FindFirstValue("AdminId");
            if (!int.TryParse(adminId, out var id))
                throw new UnauthorizedAccessException("Invalid token.");

            var result = await _mediator.Send(new GetAdminProfileQuery { Id = id });
            return Ok(ApiResponse<AdminProfileDto>.SuccessResponse(
                result,
                "Profile fetched successfully"));
        }

        [HttpPut("me")]
        [Permission("Manage Profile")]
        public async Task<ActionResult<ApiResponse<AdminProfileDto>>> UpdateMyProfile(
            [FromForm] UpdateAdminProfileCommand command)
        {
            var adminId = User.FindFirstValue("AdminId");
            if (!int.TryParse(adminId, out var id))
                throw new UnauthorizedAccessException("Invalid token.");

            command.Id = id;
            var result = await _mediator.Send(command);
            return Ok(ApiResponse<AdminProfileDto>.SuccessResponse(
                result,
                "Profile updated successfully"));
        }
    }
}
