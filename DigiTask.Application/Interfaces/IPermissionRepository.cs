using DigiTask.Core.Entities;

namespace DigiTask.Application.Interfaces
{
    public interface IPermissionRepository
    {
        Task<List<PermissionEntity>> GetAllAsync();
    }
}