using DigiTask.Core.Enum;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int UserId
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;

            var role = user?.FindFirstValue(ClaimTypes.Role);

            if (role == RoleType.SuperAdmin.ToString())
            {
                return int.Parse(user!.FindFirstValue("AdminId")!);
            }

            return int.Parse(user!.FindFirstValue("EmployeeId")!);
        }
    }

    public RoleType Role
    {
        get
        {
            var role =
                _httpContextAccessor.HttpContext?.User?
                .FindFirstValue(ClaimTypes.Role);

            return Enum.Parse<RoleType>(role!);
        }
    }
}