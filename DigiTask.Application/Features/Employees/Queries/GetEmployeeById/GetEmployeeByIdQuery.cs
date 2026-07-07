using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using MediatR;

namespace DigiTask.Application.Features.Employees.Queries.GetEmployeeById
{
    public class GetEmployeeByIdQuery : IRequest<EmployeeDto>
    {
        public int Id { get; set; }
    }

    public class GetEmployeeByIdQueryHandler
        : IRequestHandler<GetEmployeeByIdQuery, EmployeeDto>
    {
        private readonly IEmployeeRepository _employeeRepository;

        public GetEmployeeByIdQueryHandler(
            IEmployeeRepository employeeRepository)
        {
            _employeeRepository = employeeRepository;
        }

        public async Task<EmployeeDto> Handle(
            GetEmployeeByIdQuery request,
            CancellationToken cancellationToken)
        {
            var employee =
                await _employeeRepository.GetByIdAsync(request.Id);

            if (employee is null)
            {
                throw new KeyNotFoundException(
                    "Employee not found.");
            }

            return new EmployeeDto
            {
                Id = employee.Id,
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                Email=employee.Email,
                Designation = employee.Designation,
                Department = employee.Department,
                Gender = employee.Gender,
                Role = employee.Role,
                ProfileImageUrl = employee.ProfileImageUrl,
                PhoneNumber = employee.PhoneNumber,
                IsActive = employee.IsActive
            };
        }
    }
}