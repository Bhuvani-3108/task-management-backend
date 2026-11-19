using DigiTask.Application.Common.Authorization;
using DigiTask.Application.Common.Responses;
using DigiTask.Application.DTOs;
using DigiTask.Application.Features.Departments.Commands.CreateDepartment;
using DigiTask.Application.Features.Departments.Commands.DeleteDepartment;
using DigiTask.Application.Features.Departments.Commands.UpdateDepartment;
using DigiTask.Application.Features.Departments.Queries.GetAllDepartments;
using DigiTask.Application.Features.Departments.Queries.GetDepartmentById;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigiTask.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DepartmentController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DepartmentController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // GET: /api/department
        [HttpGet]
        [Permission("View Team")]
        public async Task<ActionResult<ApiResponse<List<DepartmentDto>>>> GetAll([FromQuery] bool? isActive = null)
        {
            var result = await _mediator.Send(new GetAllDepartmentsQuery { IsActive = isActive });
            return Ok(ApiResponse<List<DepartmentDto>>.SuccessResponse(result));
        }

        // GET: /api/department/dropdown
        [HttpGet("dropdown")]
        [Permission("View Team")]
        public async Task<ActionResult<ApiResponse<object>>> GetDropdown([FromQuery] bool? isActive = true)
        {
            var departments = await _mediator.Send(new GetAllDepartmentsQuery { IsActive = isActive });

            var options = departments.Select(d => new DepartmentDropdownDto
            {
                Value = d.Id,
                Label = d.DepartmentName
            }).ToList();

            var mapping = departments.ToDictionary(d => d.Id.ToString(), d => d.DepartmentName);

            return Ok(ApiResponse<object>.SuccessResponse(new
            {
                Options = options,
                DepartmentLabels = mapping
            }));
        }

        // GET: /api/department/{id}
        [HttpGet("{id:int}")]
        [Permission("View Team")]
        public async Task<ActionResult<ApiResponse<DepartmentDto>>> GetById(int id)
        {
            var result = await _mediator.Send(new GetDepartmentByIdQuery { Id = id });
            return Ok(ApiResponse<DepartmentDto>.SuccessResponse(result));
        }

        // POST: /api/department
        [HttpPost]
        [Permission("Create Team")]
        public async Task<ActionResult<ApiResponse<DepartmentDto>>> Create([FromBody] CreateDepartmentDto dto)
        {
            var result = await _mediator.Send(new CreateDepartmentCommand
            {
                DepartmentName = dto.DepartmentName
            });

            return Ok(ApiResponse<DepartmentDto>.SuccessResponse(result, "Department created successfully."));
        }

        // PUT: /api/department/{id}
        [HttpPut("{id:int}")]
        [Permission("Edit Team")]
        public async Task<ActionResult<ApiResponse<DepartmentDto>>> Update(int id, [FromBody] UpdateDepartmentDto dto)
        {
            var result = await _mediator.Send(new UpdateDepartmentCommand
            {
                Id = id,
                DepartmentName = dto.DepartmentName,
                IsActive = dto.IsActive
            });

            return Ok(ApiResponse<DepartmentDto>.SuccessResponse(result, "Department updated successfully."));
        }

        // DELETE: /api/department/{id}
        [HttpDelete("{id:int}")]
        [Permission("Delete Team")]
        public async Task<ActionResult<ApiResponse<bool>>> Delete(int id)
        {
            var result = await _mediator.Send(new DeleteDepartmentCommand { Id = id });
            return Ok(ApiResponse<bool>.SuccessResponse(result, "Department deleted successfully."));
        }
    }
}
