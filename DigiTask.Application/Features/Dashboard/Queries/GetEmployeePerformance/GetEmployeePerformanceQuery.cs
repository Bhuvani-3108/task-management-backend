using System;
using System.Collections.Generic;
using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Dashboard.Queries.GetPerformance
{
    public class GetEmployeePerformanceQuery
        : IRequest<List<EmployeePerformanceDto>>
    {
        public int CurrentUserId { get; set; }

        public RoleType CurrentUserRole { get; set; }

        public DepartmentType? Department { get; set; }

        public int? TargetEmployeeId { get; set; }

        public PerformanceFilterType FilterType { get; set; }
            = PerformanceFilterType.Monthly;

        public int? Month { get; set; }

        public int? Year { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public string? Period { get; set; }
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
            DepartmentType? department = request.Department;
            int? targetEmployeeId = request.TargetEmployeeId;

            if (request.CurrentUserRole == RoleType.SuperAdmin)
            {
                // Admin has full visibility across all departments and employees
                department = request.Department;
                targetEmployeeId = request.TargetEmployeeId;
            }
            else
            {
                var currentEmployee = await _employeeRepository
                    .GetByIdAsync(request.CurrentUserId);

                if (currentEmployee == null)
                    throw new KeyNotFoundException("Current employee not found.");

                if (request.CurrentUserRole == RoleType.TeamLead)
                {
                    // TeamLead sees only their department's employees
                    department = currentEmployee.Department;

                    if (targetEmployeeId.HasValue)
                    {
                        var targetEmp = await _employeeRepository.GetByIdAsync(targetEmployeeId.Value);
                        if (targetEmp == null || targetEmp.Department != currentEmployee.Department)
                        {
                            targetEmployeeId = null;
                        }
                    }
                }
                else if (request.CurrentUserRole == RoleType.Employee)
                {
                    // Regular Employee can ONLY see their own performance record
                    department = currentEmployee.Department;
                    targetEmployeeId = currentEmployee.Id;
                }
            }

            return await _taskRepository.GetEmployeePerformanceAsync(
                department,
                targetEmployeeId,
                request.FilterType,
                request.Month,
                request.Year,
                request.StartDate,
                request.EndDate,
                request.Period);
        }
    }
}
