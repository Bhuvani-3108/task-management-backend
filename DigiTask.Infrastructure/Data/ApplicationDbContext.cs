using DigiTask.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace DigiTask.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<AdminEntity> Admins { get; set; }

        public DbSet<RefreshTokenEntity> RefreshTokens { get; set; }

        public DbSet<RoleEntity> Roles { get; set; }

        public DbSet<EmployeeEntity> Employees { get; set; }

        public DbSet<TaskEntity> Tasks { get; set; }

        public DbSet<TaskAttachment> TaskAttachments { get; set; }

        public DbSet<SubTaskEntity> SubTasks { get; set; }

        public DbSet<NotificationEntity> Notifications { get; set; }
        public DbSet<PermissionEntity> Permissions { get; set; }

        public DbSet<RolePermissionEntity> RolePermissions { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<TaskEntity>()
                .HasOne(t => t.AssignedTo)
                .WithMany(e => e.AssignedTasks)
                .HasForeignKey(t => t.AssignedToId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TaskEntity>()
                .HasOne(t => t.AssignedBy)
                .WithMany(e => e.CreatedTasks)
                .HasForeignKey(t => t.AssignedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TaskAttachment>()
                .HasOne(a => a.TaskEntity)
                .WithMany(t => t.Attachments)
                .HasForeignKey(a => a.TaskEntityId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RolePermissionEntity>()
    .HasOne(rp => rp.Permission)
    .WithMany(p => p.RolePermissions)
    .HasForeignKey(rp => rp.PermissionId);
        }
    }
}