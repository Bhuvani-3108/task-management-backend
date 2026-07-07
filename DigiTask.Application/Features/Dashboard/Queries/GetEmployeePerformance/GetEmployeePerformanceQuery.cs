

using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Dashboard.Queries.GetPerformance
{
    public class GetEmployeePerformanceQuery
        : IRequest<List<EmployeePerformanceDto>>
    {
        public int EmployeeId { get; set; }

        public RoleType Role { get; set; }

        // Used only by SuperAdmin
        public DepartmentType? Department { get; set; }

        public PerformanceFilterType FilterType { get; set; }
            = PerformanceFilterType.Monthly;
    }

    public class GetEmployeePerformanceQueryHandler
        : IRequestHandler<GetEmployeePerformanceQuery, List<EmployeePerformanceDto>>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IEmployeeRepository _employeeRepository;

        public GetEmployeePerformanceQueryHandler(
            ITaskRepository taskRepository,
            IEmployeeRepository employeeRepository)
        {
            _taskRepository = taskRepository;
            _employeeRepository = employeeRepository;
        }

        public async Task<List<EmployeePerformanceDto>> Handle(
            GetEmployeePerformanceQuery request,
            CancellationToken cancellationToken)
        {
            DepartmentType? department = null;

            if (request.Role == RoleType.SuperAdmin)
            {
                // SuperAdmin can choose any department
                department = request.Department;
            }
            else
            {
                // Team Lead / Employee always use their own department
                var employee = await _employeeRepository
                    .GetByIdAsync(request.EmployeeId);

                if (employee == null)
                    throw new KeyNotFoundException("Employee not found.");

                department = employee.Department;
            }

            return await _taskRepository.GetEmployeePerformanceAsync(
                department,
                request.FilterType);
        }
    }
}