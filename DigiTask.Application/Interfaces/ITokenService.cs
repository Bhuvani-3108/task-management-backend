using DigiTask.Core.Entities;

namespace DigiTask.Application.Interfaces
{
    public interface ITokenService
    {
        string GenerateAccessTokenAdmin(AdminEntity admin);


        string GenerateAccessTokenEmployee(EmployeeEntity employee);

        string GenerateRefreshToken();
    }
}