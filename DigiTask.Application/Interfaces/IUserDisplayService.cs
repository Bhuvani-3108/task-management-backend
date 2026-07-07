using DigiTask.Core.Enum;

namespace DigiTask.Application.Interfaces
{
    public interface IUserDisplayService
    {
        Task<string> GetUserDisplayName(
            int id,
            RoleType role);
    }
}