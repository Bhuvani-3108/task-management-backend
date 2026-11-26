using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Permissions.Queries.GetRoleSummary
{
    public class GetRoleSummaryQuery
        : IRequest<List<RoleSummaryDto>>
    {
    }
}

namespace DigiTask.Application.Features.Permissions.Queries.GetRoleSummary
{
    public class GetRoleSummaryQueryHandler
        : IRequestHandler<GetRoleSummaryQuery, List<RoleSummaryDto>>
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IAdminRepository _adminRepository;

        public GetRoleSummaryQueryHandler(
            IEmployeeRepository employeeRepository,
            IAdminRepository adminRepository)
        {
            _employeeRepository = employeeRepository;
            _adminRepository = adminRepository;
        }

        public async Task<List<RoleSummaryDto>> Handle(
            GetRoleSummaryQuery request,
            CancellationToken cancellationToken)
        {
            var teamLeadCount =
                await _employeeRepository.GetRoleCountAsync(
                    RoleType.TeamLead);

            var employeeCount =
                await _employeeRepository.GetRoleCountAsync(
                    RoleType.Employee);

            var managementUsers =
                await _adminRepository.GetByRoleAsync(RoleType.Management);

            return new List<RoleSummaryDto>
            {
                new()
                {
                    RoleName = "Admin",
                    UserCount = 1
                },

                new()
                {
                    RoleName = "Team Lead",
                    UserCount = teamLeadCount
                },

                new()
                {
                    RoleName = "Employee",
                    UserCount = employeeCount
                },

                new()
                {
                    RoleName = "Management",
                    UserCount = managementUsers.Count
                }
            };
        }
    }
}