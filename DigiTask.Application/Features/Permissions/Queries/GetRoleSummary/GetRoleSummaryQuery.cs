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

        public GetRoleSummaryQueryHandler(
            IEmployeeRepository employeeRepository)
        {
            _employeeRepository = employeeRepository;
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

            return new List<RoleSummaryDto>
            {
                new()
                {
                    RoleName = "Admin",
                    //RoleType = "System",
                    UserCount = 1
                },

                new()
                {
                    RoleName = "Team Lead",
                    //RoleType = "Custom",
                    UserCount = teamLeadCount
                },

                new()
                {
                    RoleName = "Employee",
                    //RoleType = "Custom",
                    UserCount = employeeCount
                }
            };
        }
    }
}