using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;

namespace DigiTask.Infrastructure.Services
{
    public class UserDisplayService : IUserDisplayService
    {
        private readonly IEmployeeRepository _employeeRepository;

        public UserDisplayService(
            IEmployeeRepository employeeRepository)
        {
            _employeeRepository = employeeRepository;
        }

        public async Task<string> GetUserDisplayName(
            int id,
            RoleType role)
        {
            if (role == RoleType.SuperAdmin)
            {
                return "Admin";
            }

            var employee =
                await _employeeRepository.GetByIdAsync(id);

            if (employee == null)
                return string.Empty;

            return $"{employee.FirstName} {employee.LastName}";
        }
    }
}