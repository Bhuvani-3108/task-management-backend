using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;

namespace DigiTask.Infrastructure.Services
{
    public class UserDisplayService : IUserDisplayService
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IAdminRepository _adminRepository;

        public UserDisplayService(
            IEmployeeRepository employeeRepository,
            IAdminRepository adminRepository)
        {
            _employeeRepository = employeeRepository;
            _adminRepository = adminRepository;
        }

        public async Task<string> GetUserDisplayName(
            int id,
            RoleType role)
        {
            if (role is RoleType.SuperAdmin or RoleType.Management)
            {
                var admin = await _adminRepository.GetByIdAsync(id);
                return admin?.Name ?? "Admin";
            }

            var employee =
                await _employeeRepository.GetByIdAsync(id);

            if (employee == null)
                return string.Empty;

            return $"{employee.FirstName} {employee.LastName}";
        }

        public async Task<string?> GetUserEmail(
            int id,
            RoleType role)
        {
            if (role is RoleType.SuperAdmin or RoleType.Management)
            {
                var admin = await _adminRepository.GetByIdAsync(id);
                return admin?.Email;
            }

            var employee = await _employeeRepository.GetByIdAsync(id);
            return employee?.Email;
        }
    }
}