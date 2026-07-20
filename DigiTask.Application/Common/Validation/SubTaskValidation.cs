using DigiTask.Application.Features.SubTasks.Commands.CreateSubTask;
using DigiTask.Application.Features.SubTasks.Commands.UpdateSubTask;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;

namespace DigiTask.Application.Common.Validation
{
    public static class SubTaskValidation
    {
       
        public static void Validate(
            CreateSubTaskCommand request,
            IDateTimeProvider dateTimeProvider)
        {
            ValidateSubTask(
                request.SubTaskName,
                request.Description);

            ValidateAssignedEmployee(
                request.AssignedToId);

            ValidateDeadline(
                request.Deadline,
                dateTimeProvider);
        }

      
        public static void Validate(
            UpdateSubTaskCommand request,
            SubTaskEntity subTask,
            IDateTimeProvider dateTimeProvider)
        {
            ValidateSubTaskExists(subTask);

            ValidateSubTask(
                request.SubTaskName,
                request.Description);

            if (request.AssignedToId.HasValue)
            {
                ValidateAssignedEmployee(
                    request.AssignedToId.Value);
            }

        }

    
        private static void ValidateSubTaskExists(
            SubTaskEntity? subTask)
        {
            if (subTask == null)
                throw new KeyNotFoundException("SubTask not found.");

            if (subTask.Status == TaskStatusType.Completed)
            {
                throw new InvalidOperationException(
                    "Completed SubTask cannot be updated.");
            }
        }

      
        private static void ValidateSubTask(
            string? subTaskName,
            string? description)
        {
            if (subTaskName != null &&
                string.IsNullOrWhiteSpace(subTaskName))
            {
                throw new ArgumentException(
                    "Sub Task Name is required.");
            }

        
        }

      
        private static void ValidateAssignedEmployee(
            int assignedToId)
        {
            if (assignedToId <= 0)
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
    }
}