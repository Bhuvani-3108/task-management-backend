//using DigiTask.Application.Features.Tasks.Commands.CreateTask;
//using DigiTask.Application.Interfaces;
//using Microsoft.AspNetCore.Http;

//namespace DigiTask.Application.Common.Validation
//{
//    public static class TaskValidation
//    {
//        public static void Validate(
//            CreateTaskCommand request,
//            IDateTimeProvider dateTimeProvider)
//        {
//            if (string.IsNullOrWhiteSpace(request.TaskName))
//                throw new ArgumentException("Task Name is required.");

//            if (string.IsNullOrWhiteSpace(request.Description))
//                throw new ArgumentException("Description is required.");

//            if (request.AssignedToId <= 0)
//                throw new ArgumentException("Assigned employee is required.");

//            //if (request.AssignedById <= 0)
//            //    throw new ArgumentException("Assigned by employee is required.");

//            if (request.Deadline.Date < dateTimeProvider.Now.Date)
//                throw new ArgumentException("Deadline cannot be in the past.");
//        }

//        public static void ValidateImages(List<IFormFile>? images)
//        {
//            if (images == null || images.Count == 0)
//                return;

//            var allowedExtensions = new[]
//            {
//                ".jpg",
//                ".jpeg",
//                ".png",
//                ".webp"
//            };

//            foreach (var file in images)
//            {
//                var extension = Path.GetExtension(file.FileName).ToLower();

//                if (!allowedExtensions.Contains(extension))
//                    throw new ArgumentException(
//                        "Only image files are allowed.");

//                if (file.Length > 2 * 1024 * 1024)
//                    throw new ArgumentException(
//                        "Image size must be less than 2 MB.");
//            }
//        }
//    }
//}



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
        // =========================
        // CREATE VALIDATION
        // =========================
        public static void Validate(
            CreateTaskCommand request,
            IDateTimeProvider dateTimeProvider)
        {
            ValidateTask(request.TaskName, request.Description);

            ValidateAssignedEmployee(request.AssignedToId);

            ValidateDeadline(request.Deadline, dateTimeProvider);
        }

        // =========================
        // UPDATE VALIDATION
        // =========================
        public static void Validate(
            UpdateTaskCommand request,
            TaskEntity task,
            IDateTimeProvider dateTimeProvider)
        {
            ValidateTaskExists(task);

            ValidateTask(request.TaskName, request.Description);

            ValidateAssignedEmployee(request.AssignedToId);

            ValidateDeadline(request.Deadline, dateTimeProvider);
        }

        // =========================
        // TASK EXISTS
        // =========================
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

        // =========================
        // TASK NAME & DESCRIPTION
        // =========================
        private static void ValidateTask(
            string? taskName,
            string? description)
        {
            if (taskName != null &&
                string.IsNullOrWhiteSpace(taskName))
            {
                throw new ArgumentException(
                    "Task Name is required.");
            }

            if (description != null &&
                string.IsNullOrWhiteSpace(description))
            {
                throw new ArgumentException(
                    "Description is required.");
            }
        }

        // =========================
        // ASSIGNED EMPLOYEE
        // =========================
        private static void ValidateAssignedEmployee(
            int? assignedToId)
        {
            if (assignedToId.HasValue &&
                assignedToId <= 0)
            {
                throw new ArgumentException(
                    "Assigned employee is required.");
            }
        }

        // Overload for Create
        private static void ValidateAssignedEmployee(
            int assignedToId)
        {
            if (assignedToId <= 0)
            {
                throw new ArgumentException(
                    "Assigned employee is required.");
            }
        }

        // =========================
        // DEADLINE
        // =========================
        private static void ValidateDeadline(
            DateTime deadline,
            IDateTimeProvider dateTimeProvider)
        {
            if (deadline.Date < dateTimeProvider.Now.Date)
            {
                throw new ArgumentException(
                    "Deadline cannot be in the past.");
            }
        }

        // Overload for Update
        private static void ValidateDeadline(
            DateTime? deadline,
            IDateTimeProvider dateTimeProvider)
        {
            if (deadline.HasValue &&
                deadline.Value <= dateTimeProvider.Now)
            {
                throw new ArgumentException(
                    "Invalid deadline.");
            }
        }

        // =========================
        // IMAGE VALIDATION
        // =========================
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
    }
}