
using DigiTask.Application.Interfaces;
using MediatR;

namespace DigiTask.Application.Features.Employees.Commands.UpdateEmployeeStatus
{
    public class UpdateEmployeeStatusCommand : IRequest<bool>
    {
        public int Id { get; set; }
        public bool IsActive { get; set; }
    }

    public class UpdateEmployeeStatusCommandHandler
        : IRequestHandler<UpdateEmployeeStatusCommand, bool>
    {
        private readonly IEmployeeRepository _employeeRepository;

        public UpdateEmployeeStatusCommandHandler(
            IEmployeeRepository employeeRepository)
        {
            _employeeRepository = employeeRepository;
        }

        public async Task<bool> Handle(
            UpdateEmployeeStatusCommand request,
            CancellationToken cancellationToken)
        {
            var employee =
                await _employeeRepository.GetByIdAsync(request.Id);

            if (employee == null)
            {
                return false;
            }

            employee.IsActive = request.IsActive;

            await _employeeRepository.UpdateAsync(employee);

            return true;
        }
    }
}