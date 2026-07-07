using DigiTask.Core.Entities;

namespace DigiTask.Application.Interfaces
{
    public interface ISubTaskRepository
    {
        Task<SubTaskEntity> CreateAsync(
            SubTaskEntity subTask);

        Task<SubTaskEntity?> GetByIdAsync(int id);

        Task<List<SubTaskEntity>> GetAllAsync();

        //Task<List<SubTaskEntity>> GetByTaskIdAsync(int taskId);

        Task<SubTaskEntity> UpdateAsync(SubTaskEntity subTask);

        //Task<bool> DeleteAsync(int id);

    }
}