using DigiTask.Core.Entities;
using DigiTask.Core.Enum;

namespace DigiTask.Application.Interfaces
{
    public interface IEmployeeRepository
    {
        Task<EmployeeEntity?> GetByEmailAsync(string email);

        Task<EmployeeEntity?> GetByIdAsync(int id);

        Task<List<EmployeeEntity>> GetByIdsAsync(IEnumerable<int> ids);

        Task<EmployeeEntity> CreateAsync(EmployeeEntity employee);

        //Task<List<EmployeeEntity>> GetAllAsync();

        Task UpdateAsync(EmployeeEntity employee);

        Task DeleteAsync(EmployeeEntity employee);

        Task<int> GetRoleCountAsync(RoleType role);

        //Task<List<EmployeeEntity>> SearchAsync(string? search);

        Task<int> GetTotalEmployeesCountAsync();

        Task<(IEnumerable<EmployeeEntity> Items, int TotalCount)> GetAllAsync(
        string? search,
        int? department,
        bool? isActive,
        int page,
        int pageSize);
        Task<List<EmployeeEntity>> GetByDepartmentAsync(int department);
    }

}