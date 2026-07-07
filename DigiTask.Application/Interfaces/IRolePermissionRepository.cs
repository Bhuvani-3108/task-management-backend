using DigiTask.Core.Entities;
using DigiTask.Core.Enum;

namespace DigiTask.Application.Interfaces
{
    public interface IRolePermissionRepository
    {
        Task<List<RolePermissionEntity>> GetByRoleAsync(RoleType role);

        Task<List<RolePermissionEntity>> GetAllAsync();

        Task DeleteByRoleAsync(RoleType role);

        Task AddRangeAsync(List<RolePermissionEntity> permissions);

        Task<bool> HasPermissionAsync(RoleType role, string permission);

    }
}