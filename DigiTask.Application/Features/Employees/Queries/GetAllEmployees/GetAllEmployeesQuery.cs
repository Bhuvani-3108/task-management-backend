using DigiTask.Application.Common.Models;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Employees.Queries.GetAllEmployees
{
    public class GetAllEmployeesQuery : IRequest<PagedResult<EmployeeDto>>
    {
        public string? Search { get; set; }
        public DepartmentType? Department { get; set; }
        public int Page { get; set; } = 1;

        public bool? IsActive { get; set; }
        public int PageSize { get; set; } = 10;
    }
    public class GetAllEmployeesQueryHandler
        : IRequestHandler<GetAllEmployeesQuery, PagedResult<EmployeeDto>>
    {
        private readonly IEmployeeRepository _employeeRepository;

        public GetAllEmployeesQueryHandler(
            IEmployeeRepository employeeRepository)
        {
            _employeeRepository = employeeRepository;
        }

        public async Task<PagedResult<EmployeeDto>> Handle(
       GetAllEmployeesQuery request,
       CancellationToken cancellationToken)
        {
            var (employees, totalCount) =
                await _employeeRepository.GetAllAsync(
                    request.Search,
                    request.Department,
                    request.IsActive,
                    request.Page,
                    request.PageSize);

            var items = employees.Select(employee => new EmployeeDto
            {
                Id = employee.Id,
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                Email = employee.Email,
                Designation = employee.Designation,
                Department = employee.Department,
                ProfileImageUrl = employee.ProfileImageUrl,
                Role = employee.Role,
                IsActive = employee.IsActive
            }).ToList();

            return new PagedResult<EmployeeDto>
            {
                Items = items,
                TotalCount = totalCount,
                CurrentPage = request.Page,
                PageSize = request.PageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / request.PageSize)
            };
        }
    }
}