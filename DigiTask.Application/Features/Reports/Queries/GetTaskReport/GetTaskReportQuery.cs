using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Reports.Queries.GetTaskReport
{
    public class GetTaskReportQuery : IRequest<TaskReportDto>
    {
        public int? Department { get; set; }
        public int? EmployeeId { get; set; }
        public string? FilterType { get; set; }
        public int? Month { get; set; }
        public int? Year { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool SummaryOnly { get; set; }
        public int CurrentUserId { get; set; }
        public string? CurrentUserEmail { get; set; }
        public RoleType CurrentUserRole { get; set; }
    }

    public class GetTaskReportQueryHandler : IRequestHandler<GetTaskReportQuery, TaskReportDto>
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IDateTimeProvider _dateTimeProvider;

        public GetTaskReportQueryHandler(
            ITaskRepository taskRepository,
            IEmployeeRepository employeeRepository,
            IDateTimeProvider dateTimeProvider)
        {
            _taskRepository = taskRepository;
            _employeeRepository = employeeRepository;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<TaskReportDto> Handle(GetTaskReportQuery request, CancellationToken cancellationToken)
        {
            int? department = request.Department;
            int? employeeId = request.EmployeeId;

            // Restrict scope based on role if not SuperAdmin
            if (!request.CurrentUserRole.IsAdministrator())
            {
                EmployeeEntity? currentEmployee = null;
                if (request.CurrentUserId > 0)
                {
                    currentEmployee = await _employeeRepository.GetByIdAsync(request.CurrentUserId);
                }
                if (currentEmployee == null && !string.IsNullOrEmpty(request.CurrentUserEmail))
                {
                    currentEmployee = await _employeeRepository.GetByEmailAsync(request.CurrentUserEmail);
                }

                if (currentEmployee != null)
                {
                    if (request.CurrentUserRole == RoleType.TeamLead)
                    {
                        // TeamLead sees only their department's employees
                        department = currentEmployee.Department;
                        if (employeeId.HasValue && employeeId.Value > 0)
                        {
                            var targetEmp = await _employeeRepository.GetByIdAsync(employeeId.Value);
                            // If selected employee belongs to TeamLead's department, keep employeeId; otherwise restrict to entire department
                            if (targetEmp == null || targetEmp.Department != currentEmployee.Department)
                            {
                                employeeId = null;
                            }
                        }
                    }
                    else if (request.CurrentUserRole == RoleType.Employee)
                    {
                        // Regular Employee can ONLY see and download their own performance report
                        department = currentEmployee.Department;
                        employeeId = currentEmployee.Id;
                    }
                }
                else
                {
                    // Fallback if employee record wasn't found in DB
                    if (request.CurrentUserRole == RoleType.Employee && request.CurrentUserId > 0)
                    {
                        employeeId = request.CurrentUserId;
                    }
                }
            }

            return await _taskRepository.GetTaskReportAsync(
                department,
                employeeId,
                request.FilterType,
                request.Month,
                request.Year,
                request.StartDate,
                request.EndDate,
                _dateTimeProvider.Now,
                request.SummaryOnly);
        }
    }
}
