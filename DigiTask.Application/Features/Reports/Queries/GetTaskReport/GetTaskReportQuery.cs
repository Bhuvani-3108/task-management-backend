using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;

namespace DigiTask.Application.Features.Reports.Queries.GetTaskReport
{
    public class GetTaskReportQuery : IRequest<TaskReportDto>
    {
        public DepartmentType? Department { get; set; }
        public int? EmployeeId { get; set; }
        public string? FilterType { get; set; }
        public int? Month { get; set; }
        public int? Year { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int CurrentUserId { get; set; }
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
            DepartmentType? department = request.Department;
            int? employeeId = request.EmployeeId;

            // Restrict scope based on role if not SuperAdmin
            if (request.CurrentUserRole != RoleType.SuperAdmin)
            {
                var currentEmployee = await _employeeRepository.GetByIdAsync(request.CurrentUserId);
                if (currentEmployee == null)
                    throw new KeyNotFoundException("Current user not found.");

                if (request.CurrentUserRole == RoleType.TeamLead)
                {
                    department = currentEmployee.Department;
                    if (employeeId.HasValue)
                    {
                        var targetEmp = await _employeeRepository.GetByIdAsync(employeeId.Value);
                        if (targetEmp == null || targetEmp.Department != currentEmployee.Department)
                        {
                            employeeId = null;
                        }
                    }
                }
                else if (request.CurrentUserRole == RoleType.Employee)
                {
                    department = currentEmployee.Department;
                    employeeId = currentEmployee.Id;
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
                _dateTimeProvider.Now);
        }
    }
}
