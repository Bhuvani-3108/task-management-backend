using DigiTask.Application.Common.Authorization;
using DigiTask.Application.DTOs;
using DigiTask.Application.Features.Permissions.Commands.UpdateRolePermission;
using DigiTask.Application.Features.Permissions.Queries.GetPermissions;
using DigiTask.Application.Features.Permissions.Queries.GetRolePermissionPreview;
using DigiTask.Application.Features.Permissions.Queries.GetRoleSummary;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigiTask.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]

    public class PermissionController : ControllerBase
    {
        private readonly IMediator _mediator;

        public PermissionController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        [Permission("View Roles and Permission")]
        public async Task<ActionResult<List<PermissionDto>>> GetPermissions()

        {
            var result = await _mediator.Send(
                new GetPermissionsQuery());

            return Ok(result);
        }
        [HttpGet("roles")]
        [Permission("View Roles and Permission")]
        public async Task<ActionResult<List<RoleSummaryDto>>> GetRoles()
        {
            var result = await _mediator.Send(
                new GetRoleSummaryQuery());

            return Ok(result);
        }


        [HttpGet("preview")]
        [Permission("View Roles and Permission")]
        public async Task<ActionResult<List<RolePermissionPreviewDto>>> GetRolePermissionPreview()
        {
            var result = await _mediator.Send(
                new GetRolePermissionPreviewQuery());

            return Ok(result);
        }

        [HttpPut("role")]
        [Permission("Manage Roles and Permission")]
        public async Task<ActionResult<UpdateRolePermissionDto>> UpdateRolePermissions(
                [FromBody] UpdateRolePermissionCommand command)
        {
            var result = await _mediator.Send(command);

            return Ok(result);
        }
    }
}