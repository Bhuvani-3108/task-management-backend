using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Employees.Queries.GetEmployeesByDepartment
{
    public class GetEmployeesByDepartmentQuery
        : IRequest<List<EmployeeDropdownDto>>
    {
        public DepartmentType Department { get; set; }
    }

    public class GetEmployeesByDepartmentQueryHandler
        : IRequestHandler<GetEmployeesByDepartmentQuery, List<EmployeeDropdownDto>>
    {
        private readonly IEmployeeRepository _employeeRepository;

        public GetEmployeesByDepartmentQueryHandler(
            IEmployeeRepository employeeRepository)
        {
            _employeeRepository = employeeRepository;
        }

        public async Task<List<EmployeeDropdownDto>> Handle(
            GetEmployeesByDepartmentQuery request,
            CancellationToken cancellationToken)
        {
            var employees = await _employeeRepository
                .GetByDepartmentAsync(request.Department);

            return employees.Select(employee => new EmployeeDropdownDto
            {
                Id = employee.Id,
                Name = $"{employee.FirstName} {employee.LastName}"
            }).ToList();
        }
    }
}