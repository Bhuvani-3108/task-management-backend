using DigiTask.Core.Enum;

public interface ICurrentUserService
{
    int UserId { get; }
    RoleType Role { get; }
}