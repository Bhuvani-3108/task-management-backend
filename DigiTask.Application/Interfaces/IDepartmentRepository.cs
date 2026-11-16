using DigiTask.Core.Entities;

namespace DigiTask.Application.Interfaces
{
    public interface IDepartmentRepository
    {
        Task<List<DepartmentEntity>> GetAllAsync(bool? isActive = null);

        Task<DepartmentEntity?> GetByIdAsync(int id);

        Task<DepartmentEntity?> GetByNameAsync(string name);

        Task<bool> ExistsAsync(string name, int? excludeId = null);

        Task<DepartmentEntity> CreateAsync(DepartmentEntity department);

        Task UpdateAsync(DepartmentEntity department);

        Task DeleteAsync(DepartmentEntity department);

        Task<int> GetTotalCountAsync();
    }
}

