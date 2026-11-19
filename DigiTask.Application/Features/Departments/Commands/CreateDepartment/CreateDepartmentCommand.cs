using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using MediatR;

namespace DigiTask.Application.Features.Departments.Commands.CreateDepartment
{
    public class CreateDepartmentCommand : IRequest<DepartmentDto>
    {
        public string DepartmentName { get; set; } = string.Empty;
    }

    public class CreateDepartmentCommandHandler : IRequestHandler<CreateDepartmentCommand, DepartmentDto>
    {
        private readonly IDepartmentRepository _departmentRepository;

        public CreateDepartmentCommandHandler(IDepartmentRepository departmentRepository)
        {
            _departmentRepository = departmentRepository;
        }

        public async Task<DepartmentDto> Handle(CreateDepartmentCommand request, CancellationToken cancellationToken)
        {
            var trimmedName = request.DepartmentName?.Trim();

            if (string.IsNullOrWhiteSpace(trimmedName))
                throw new ArgumentException("Department name is required.");

            if (await _departmentRepository.ExistsAsync(trimmedName))
                throw new InvalidOperationException($"Department '{trimmedName}' already exists.");

            var department = new DepartmentEntity
            {
                DepartmentName = trimmedName,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var created = await _departmentRepository.CreateAsync(department);

            return new DepartmentDto
            {
                Id = created.Id,
                DepartmentName = created.DepartmentName,
                IsActive = created.IsActive,
                CreatedAt = created.CreatedAt,
                UpdatedAt = created.UpdatedAt
            };
        }
    }
}

