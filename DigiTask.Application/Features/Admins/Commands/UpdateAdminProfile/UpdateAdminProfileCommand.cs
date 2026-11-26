using DigiTask.Application.DTOs;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Enum;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Net.Mail;

namespace DigiTask.Application.Features.Admins.Commands.UpdateAdminProfile
{
    public class UpdateAdminProfileCommand : IRequest<AdminProfileDto>
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public IFormFile? ProfileImage { get; set; }
        public bool RemoveProfileImage { get; set; }
        [BindNever]
        public bool ManagementOnly { get; set; }
        [BindNever]
        public bool AdminOnly { get; set; }
    }

    public class UpdateAdminProfileCommandHandler
        : IRequestHandler<UpdateAdminProfileCommand, AdminProfileDto>
    {
        private readonly IAdminRepository _adminRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IFileService _fileService;
        private readonly IDateTimeProvider _dateTimeProvider;

        public UpdateAdminProfileCommandHandler(
            IAdminRepository adminRepository,
            IEmployeeRepository employeeRepository,
            IFileService fileService,
            IDateTimeProvider dateTimeProvider)
        {
            _adminRepository = adminRepository;
            _employeeRepository = employeeRepository;
            _fileService = fileService;
            _dateTimeProvider = dateTimeProvider;
        }

        public async Task<AdminProfileDto> Handle(
            UpdateAdminProfileCommand request,
            CancellationToken cancellationToken)
        {
            var admin = await _adminRepository.GetByIdAsync(request.Id);
            if (admin == null)
                throw new KeyNotFoundException("Admin profile not found.");
            if (request.ManagementOnly && admin.Role != RoleType.Management)
                throw new KeyNotFoundException("Management profile not found.");
            if (request.AdminOnly && admin.Role != RoleType.SuperAdmin)
                throw new KeyNotFoundException("Admin profile not found.");

            if (string.IsNullOrWhiteSpace(request.Name))
                throw new ArgumentException("Name is required.");
            if (string.IsNullOrWhiteSpace(request.Email))
                throw new ArgumentException("Email is required.");
            var name = request.Name.Trim();
            var email = request.Email.Trim().ToLowerInvariant();
            if (name.Length > 200)
                throw new ArgumentException("Name must be at most 200 characters.");
            try
            {
                _ = new MailAddress(email);
            }
            catch (FormatException)
            {
                throw new ArgumentException("Invalid email address.");
            }

            ValidateProfileImage(request.ProfileImage);

            if (!string.Equals(admin.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                var existingAdmin = await _adminRepository.GetByEmailAsync(email);
                var existingEmployee = await _employeeRepository.GetByEmailAsync(email);
                if ((existingAdmin != null && existingAdmin.Id != admin.Id) ||
                    existingEmployee != null)
                    throw new InvalidOperationException("Email already exists.");
            }

            string? newImagePath = null;
            if (!request.RemoveProfileImage && request.ProfileImage != null)
                newImagePath = await _fileService.UploadFileAsync(request.ProfileImage, "admins");

            if ((request.RemoveProfileImage || newImagePath != null) &&
                !string.IsNullOrWhiteSpace(admin.ProfileImageUrl))
                _fileService.DeleteFile(admin.ProfileImageUrl);

            if (request.RemoveProfileImage)
                admin.ProfileImageUrl = null;
            else if (newImagePath != null)
                admin.ProfileImageUrl = newImagePath;

            admin.Name = name;
            admin.Email = email;
            admin.UpdatedAt = _dateTimeProvider.Now;
            await _adminRepository.UpdateAsync(admin);

            return new AdminProfileDto
            {
                Id = admin.Id,
                Name = admin.Name,
                Email = admin.Email,
                ProfileImageUrl = admin.ProfileImageUrl,
                Role = admin.Role
            };
        }

        private static void ValidateProfileImage(IFormFile? file)
        {
            if (file == null)
                return;

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" }.Contains(extension))
                throw new ArgumentException("Only image files are allowed.");
            if (file.Length > 2 * 1024 * 1024)
                throw new ArgumentException("Image size must be less than 2 MB.");
        }
    }
}
