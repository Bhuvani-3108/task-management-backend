using DigiTask.Application.Interfaces;
using DigiTask.Core.Options;
using DigiTask.Infrastructure.Data;
using DigiTask.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using DigiTask.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authorization;
using DigiTask.Infrastructure.Authorization;
using DigiTask.Infrastructure.Settings;
using Microsoft.Extensions.Options;

namespace DigiTask.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var connectionString = configuration
                .GetSection(ConnectionStringOptions.SectionName)
                .Get<ConnectionStringOptions>()!
                .DefaultConnection;

            if (!connectionString.Contains("AllowPublicKeyRetrieval", StringComparison.OrdinalIgnoreCase))
            {
                if (!connectionString.TrimEnd().EndsWith(";"))
                    connectionString += ";";
                connectionString += "AllowPublicKeyRetrieval=True;";
            }

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseMySql(
                    connectionString,
                    ServerVersion.AutoDetect(connectionString)));

            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

            services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();

            services.AddScoped<IAdminRepository, AdminRepository>();    

            services.AddScoped<IEmployeeRepository, EmployeeRepository>();

            //services.AddScoped<IRoleRepository, RoleRepository>();

            services.AddScoped<ITaskRepository, TaskRepository>();

            services.AddScoped<IDepartmentRepository, DepartmentRepository>();

            //AddScoped<ISettingsRepository, SettingsRepository>();
            services.AddScoped<IRolePermissionRepository,RolePermissionRepository>();

            services.AddScoped<IPermissionRepository,PermissionRepository>();


            services.AddScoped<ISubTaskRepository,SubTaskRepository>();

            services.AddScoped<IAuthorizationHandler, PermissionHandler>();

            services.AddSingleton<IAuthorizationMiddlewareResultHandler,
                CustomAuthorizationMiddlewareResultHandler>();

            services.AddScoped<IPasswordService, PasswordService>();

            services.AddScoped<ITokenService, TokenService>();

            services.AddScoped<IFileService, FileService>();

            services.AddScoped<INotificationService,NotificationService>();

            services.AddHttpContextAccessor();

            services.AddScoped<ICurrentUserService, CurrentUserService>();

            services.AddScoped<IUserDisplayService, UserDisplayService>();

            services.Configure<EmailSettings>(
                configuration.GetSection("EmailSettings"));

            services.AddScoped<IEmailService, EmailService>();

            services.AddScoped<IReportPdfService, ReportPdfService>();

            services.AddHostedService<NotificationCleanupService>();

            return services;
        }
    }
}

