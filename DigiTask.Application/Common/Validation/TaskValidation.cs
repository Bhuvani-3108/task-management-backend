
using DigiTask.Application.Features.Tasks.Commands.CreateTask;
using DigiTask.Application.Features.Tasks.Commands.UpdateTask;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using Microsoft.AspNetCore.Http;

namespace DigiTask.Application.Common.Validation
{
    public static class TaskValidation
    {

        public static void Validate(
            CreateTaskCommand request,
            IDateTimeProvider dateTimeProvider)
        {
            ValidateTask(request.TaskName);
            ValidateDepartment(request.Department);

            ValidateAssignedEmployees(request.AssignedToIds);

            ValidateDeadline(request.Deadline, dateTimeProvider);
        }

        public static void Validate(
            UpdateTaskCommand request,
            TaskEntity task)
        {
            ValidateTaskExists(task);
            if (request.Department.HasValue)
                ValidateDepartment(request.Department.Value);

            if (request.AssignedToIds != null)
            {
                ValidateAssignedEmployees(request.AssignedToIds);
            }

        }

        private static void ValidateTaskExists(TaskEntity? task)
        {
            if (task == null)
                throw new KeyNotFoundException("Task not found.");

            if (task.Status == TaskStatusType.Completed)
            {
                throw new InvalidOperationException(
                    "Completed task cannot be updated.");
            }
        }

        private static void ValidateTask(
            string? taskName)
        {
            if (taskName != null &&
                string.IsNullOrWhiteSpace(taskName))
            {
                throw new ArgumentException(
                    "Task Name is required.");
            }
        }

        private static void ValidateDepartment(int departmentId)
        {
            if (departmentId <= 0)
                throw new ArgumentException("Invalid department.");
        }

        private static void ValidateAssignedEmployees(
        List<int> assignedToIds)
        {
            if (assignedToIds == null || !assignedToIds.Any())
            {
                throw new ArgumentException(
                    "At least one employee must be assigned.");
            }

            if (assignedToIds.Any(x => x <= 0))
            {
                throw new ArgumentException(
                    "Invalid employee selected.");
            }
        }

        private static void ValidateDeadline(
       DateTime deadline,
       IDateTimeProvider dateTimeProvider)
        {
            if (deadline <= dateTimeProvider.UtcNow)
            {
                throw new ArgumentException(
                    "Deadline must be a future date and time.");
            }
        }

        public static void ValidateImages(List<IFormFile>? images)
        {
            if (images == null || images.Count == 0)
                return;

            var allowedExtensions = new[]
            {
                ".jpg",
                ".jpeg",
                ".png",
                ".webp"
            };

            foreach (var file in images)
            {
                var extension =
                    Path.GetExtension(file.FileName).ToLower();

                if (!allowedExtensions.Contains(extension))
                    throw new ArgumentException(
                        "Only image files are allowed.");

                if (file.Length > 2 * 1024 * 1024)
                    throw new ArgumentException(
                        "Image size must be less than 2 MB.");
            }
        }
        public static void ValidateEditPermission(
           TaskEntity task,
           int currentUserId,
           RoleType currentUserRole)


        {

            // SuperAdmin can edit any task
            if (currentUserRole == RoleType.SuperAdmin)
            {
                return;
            }

            // Only the task creator or primary assignee may manage the task.
            if (task.AssignedById == currentUserId || task.AssignedToId == currentUserId)
            {
                return;
            }

            throw new UnauthorizedAccessException(
                "You are not authorized to edit this task.");
        }



    }


}
