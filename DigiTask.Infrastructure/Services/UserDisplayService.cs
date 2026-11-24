using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;

namespace DigiTask.Infrastructure.Services
{
    public class UserDisplayService : IUserDisplayService
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IAdminRepository _adminRepository;
        private readonly Dictionary<(int Id, RoleType Role), string> _displayNameCache = new();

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
            var key = (id, role);
            if (_displayNameCache.TryGetValue(key, out var cachedName))
            {
                return cachedName;
            }

            string displayName;
            if (role is RoleType.SuperAdmin or RoleType.Management)
            {
                var admin = await _adminRepository.GetByIdAsync(id);
                displayName = admin?.Name ?? "Admin";
            }
            else
            {
                var employee = await _employeeRepository.GetByIdAsync(id);
                displayName = employee == null
                    ? string.Empty
                    : $"{employee.FirstName} {employee.LastName}";
            }

            _displayNameCache[key] = displayName;
            return displayName;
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