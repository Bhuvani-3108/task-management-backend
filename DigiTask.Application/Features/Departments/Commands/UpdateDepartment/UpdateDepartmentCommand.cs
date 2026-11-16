using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using MediatR;

namespace DigiTask.Application.Features.Departments.Commands.UpdateDepartment
{
    public class UpdateDepartmentCommand : IRequest<DepartmentDto>
    {
        public int Id { get; set; }

        public string DepartmentName { get; set; } = string.Empty;

        public bool? IsActive { get; set; }
    }

    public class UpdateDepartmentCommandHandler : IRequestHandler<UpdateDepartmentCommand, DepartmentDto>
    {
        private readonly IDepartmentRepository _departmentRepository;

        public UpdateDepartmentCommandHandler(IDepartmentRepository departmentRepository)
        {
            _departmentRepository = departmentRepository;
        }

        public async Task<DepartmentDto> Handle(UpdateDepartmentCommand request, CancellationToken cancellationToken)
        {
            var department = await _departmentRepository.GetByIdAsync(request.Id);

            if (department == null)
                throw new KeyNotFoundException($"Department with ID {request.Id} not found.");

            var trimmedName = request.DepartmentName?.Trim();

            if (!string.IsNullOrWhiteSpace(trimmedName))
            {
                if (await _departmentRepository.ExistsAsync(trimmedName, request.Id))
                    throw new InvalidOperationException($"Department '{trimmedName}' already exists.");

                department.DepartmentName = trimmedName;
            }

            if (request.IsActive.HasValue)
            {
                department.IsActive = request.IsActive.Value;
            }

            await _departmentRepository.UpdateAsync(department);

            return new DepartmentDto
            {
                Id = department.Id,
                DepartmentName = department.DepartmentName,
                IsActive = department.IsActive,
                CreatedAt = department.CreatedAt,
                UpdatedAt = department.UpdatedAt
            };
        }
    }
}

