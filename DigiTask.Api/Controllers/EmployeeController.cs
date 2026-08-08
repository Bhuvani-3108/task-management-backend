using DigiTask.Application.Common.Authorization;
using DigiTask.Application.Common.Models;
using DigiTask.Application.Common.Responses;
using DigiTask.Application.DTOs;
using DigiTask.Application.Features.Employees.Commands.CreateEmployee;
using DigiTask.Application.Features.Employees.Commands.UpdateEmployee;
using DigiTask.Application.Features.Employees.Commands.UpdateEmployeeStatus;
using DigiTask.Application.Features.Employees.Queries.GetAllEmployees;
using DigiTask.Application.Features.Employees.Queries.GetEmployeeById;
using DigiTask.Application.Features.Employees.Queries.GetEmployeesByDepartment;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;

namespace DigiTask.API.Controllers
{
    [ApiController]
    [Route("api/employees")]
    [Authorize]

    public class EmployeeController(IMediator mediator) : ControllerBase
    {
        private readonly IMediator _mediator = mediator;

        [HttpPost]
        [Permission("Create Team")]

        public async Task<ActionResult<ApiResponse<EmployeeDto>>> CreateEmployee(
            [FromBody] CreateEmployeeCommand command)
        {
            var result = await _mediator.Send(command);

            return Ok(
                ApiResponse<EmployeeDto>.SuccessResponse(
                    result,

                    "Employee created successfully"));
        }

        [HttpPut("{id}")]
        [Permission("Edit Team")]

        public async Task<ActionResult<ApiResponse<UpdateEmployeeDto>>> UpdateEmployee(
        int id,
        [FromForm] UpdateEmployeeCommand command)
        {
            command.Id = id;

            var result = await _mediator.Send(command);

            return Ok(
                ApiResponse<UpdateEmployeeDto>.SuccessResponse(
                    result,
                    "Employee updated successfully"));
        }

        [HttpPatch("{id}/status")]
        [Permission("Edit Team")]

        public async Task<ActionResult<ApiResponse<bool>>> UpdateEmployeeStatus(
           int id,
           [FromBody] UpdateEmployeeStatusRequest request)
        {
            var command = new UpdateEmployeeStatusCommand
            {
                Id = id,
                IsActive = request.IsActive
            };

            var result = await _mediator.Send(command);

            return Ok(
                ApiResponse<bool>.SuccessResponse(
                    result,
                    "Employee status updated successfully"));
        }

        [HttpGet]
        [Permission("View Team")]

        public async Task<ActionResult<ApiResponse<PagedResult<EmployeeDto>>>> GetAllEmployees(
      [FromQuery] GetAllEmployeesQuery query)
        {
            var result = await _mediator.Send(query);

            return Ok(
                ApiResponse<PagedResult<EmployeeDto>>
                    .SuccessResponse(result));
        }

        [HttpGet("{id}")]
        [Permission("View Team")]

        public async Task<ActionResult<ApiResponse<EmployeeDto>>> GetEmployeeById(int id)
        {
            var result = await _mediator.Send(
                new GetEmployeeByIdQuery
                {
                    Id = id
                });

            return Ok(
                ApiResponse<EmployeeDto>
                    .SuccessResponse(
                        result,
                        "Employee fetched successfully"));
        }

        [HttpPut("me")]
        [Permission("Manage Profile")]
        public async Task<ActionResult<ApiResponse<UpdateEmployeeDto>>> UpdateMyProfile(
    [FromForm] UpdateEmployeeCommand command)
        {
            var employeeId = User.FindFirstValue("EmployeeId");

            if (string.IsNullOrEmpty(employeeId))
                throw new UnauthorizedAccessException("Invalid token.");

            command.Id = int.Parse(employeeId);

            var result = await _mediator.Send(command);

            return Ok(
                ApiResponse<UpdateEmployeeDto>.SuccessResponse(
                    result,
                    "Profile updated successfully"));
        }


        [HttpGet("me")]
        [Permission("Manage Profile")]
        public async Task<ActionResult<ApiResponse<EmployeeDto>>> GetMyProfile()
        {
            var employeeId = User.FindFirstValue("EmployeeId");

            if (string.IsNullOrEmpty(employeeId))
                throw new UnauthorizedAccessException("Invalid token.");

            var result = await _mediator.Send(
                new GetEmployeeByIdQuery
                {
                    Id = int.Parse(employeeId)
                });

            return Ok(
                ApiResponse<EmployeeDto>.SuccessResponse(
                    result,
                    "Profile fetched successfully"));
        }



        [HttpGet("department/{department}")]
        [Permission("View Team")]
        public async Task<ActionResult<ApiResponse<List<EmployeeDropdownDto>>>> GetEmployeesByDepartment(
    DepartmentType department)
        {
            var result = await _mediator.Send(
                new GetEmployeesByDepartmentQuery
                {
                    Department = department
                });

            return Ok(
                ApiResponse<List<EmployeeDropdownDto>>
                    .SuccessResponse(result));
        }

    }
}