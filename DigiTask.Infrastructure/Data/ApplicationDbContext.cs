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

        public DbSet<TaskAssignee> TaskAssignees { get; set; }

        public DbSet<TaskActivityEntity> TaskActivities { get; set; }

        public DbSet<SubTaskActivityEntity> SubTaskActivityType { get; set; }

        public DbSet<DepartmentEntity> Departments { get; set; }

        public DbSet<PasswordResetTokenEntity> PasswordResetTokens { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<TaskEntity>()
                .Property(t => t.DeadlineHasTime)
                .HasDefaultValue(true);

            modelBuilder.Entity<SubTaskEntity>()
                .Property(t => t.DeadlineHasTime)
                .HasDefaultValue(true);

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


            modelBuilder.Entity<TaskAssignee>()
                .HasOne(x => x.Task)
                .WithMany(x => x.TaskAssignees)
                .HasForeignKey(x => x.TaskId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TaskAssignee>()
                .HasOne(x => x.Employee)
                .WithMany(x => x.TaskAssignees)
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);


            modelBuilder.Entity<TaskActivityEntity>()
                .HasOne(x => x.Task)
                .WithMany(x => x.Activities)
                .HasForeignKey(x => x.TaskId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TaskActivityEntity>()
                .HasOne(x => x.ChangedBy)
                .WithMany(x => x.TaskActivities)
                .HasForeignKey(x => x.ChangedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TaskActivityEntity>()
                .HasOne(x => x.AssignedTo)
                .WithMany()
                .HasForeignKey(x => x.AssignedToId)
                .OnDelete(DeleteBehavior.Restrict);


            modelBuilder.Entity<SubTaskEntity>()
                .HasOne(x => x.Task)
                .WithMany(x => x.SubTasks)
                .HasForeignKey(x => x.TaskId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SubTaskEntity>()
                .HasOne(x => x.AssignedTo)
                .WithMany()
                .HasForeignKey(x => x.AssignedToId)
                .OnDelete(DeleteBehavior.Restrict);


            modelBuilder.Entity<SubTaskActivityEntity>()
                .HasOne(x => x.SubTask)
                .WithMany(x => x.Activities)
                .HasForeignKey(x => x.SubTaskId)
                .OnDelete(DeleteBehavior.Cascade);


            modelBuilder.Entity<NotificationEntity>()
                .Property(x => x.Type)
                .HasConversion<string>();

            modelBuilder.Entity<NotificationEntity>()
                .Property(x => x.UserRole)
                .HasConversion<string>();

            modelBuilder.Entity<EmployeeEntity>()
                .Property(x => x.Designation)
                .HasMaxLength(100);

            modelBuilder.Entity<PasswordResetTokenEntity>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Email).IsRequired().HasMaxLength(256);
                entity.Property(e => e.Token).IsRequired().HasMaxLength(256);
                entity.HasIndex(e => e.Email);
                entity.HasIndex(e => e.Token);
            });

        }
    }
}