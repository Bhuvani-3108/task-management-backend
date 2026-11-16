using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using MediatR;

namespace DigiTask.Application.Features.Departments.Queries.GetDepartmentById
{
    public class GetDepartmentByIdQuery : IRequest<DepartmentDto>
    {
        public int Id { get; set; }
    }

    public class GetDepartmentByIdQueryHandler : IRequestHandler<GetDepartmentByIdQuery, DepartmentDto>
    {
        private readonly IDepartmentRepository _departmentRepository;

        public GetDepartmentByIdQueryHandler(IDepartmentRepository departmentRepository)
        {
            _departmentRepository = departmentRepository;
        }

        public async Task<DepartmentDto> Handle(GetDepartmentByIdQuery request, CancellationToken cancellationToken)
        {
            var d = await _departmentRepository.GetByIdAsync(request.Id);

            if (d == null)
                throw new KeyNotFoundException($"Department with ID {request.Id} not found.");

            return new DepartmentDto
            {
                Id = d.Id,
                DepartmentName = d.DepartmentName,
                IsActive = d.IsActive,
                CreatedAt = d.CreatedAt,
                UpdatedAt = d.UpdatedAt
            };
        }
    }
}

