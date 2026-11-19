using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Departments.Commands.DeleteDepartment
{
    public class DeleteDepartmentCommand : IRequest<bool>
    {
        public int Id { get; set; }
    }

    public class DeleteDepartmentCommandHandler : IRequestHandler<DeleteDepartmentCommand, bool>
    {
        private readonly IDepartmentRepository _departmentRepository;
        private readonly IEmployeeRepository _employeeRepository;

        public DeleteDepartmentCommandHandler(
            IDepartmentRepository departmentRepository,
            IEmployeeRepository employeeRepository)
        {
            _departmentRepository = departmentRepository;
            _employeeRepository = employeeRepository;
        }

        public async Task<bool> Handle(DeleteDepartmentCommand request, CancellationToken cancellationToken)
        {
            var department = await _departmentRepository.GetByIdAsync(request.Id);

            if (department == null)
                throw new KeyNotFoundException($"Department with ID {request.Id} not found.");

            // Check if active employees belong to this department before hard deleting
            var employeesInDept = await _employeeRepository.GetByDepartmentAsync((DepartmentType)request.Id);
            if (employeesInDept.Any())
            {
                throw new InvalidOperationException($"Cannot delete department '{department.DepartmentName}' because {employeesInDept.Count} active employee(s) are assigned to it.");
            }

            // Hard delete: permanently remove from database
            await _departmentRepository.DeleteAsync(department);

            return true;
        }
    }
}
