using DigiTask.Application.Features.SubTasks.Commands.CreateSubTask;
using DigiTask.Application.Features.SubTasks.Commands.UpdateSubTask;
using DigiTask.Application.Interfaces;
using DigiTask.Core.Entities;
using DigiTask.Core.Enum;
using System.Threading.Tasks;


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

            // CompletedAt is also checked for records created by older versions.
            if (subTask.Status == TaskStatusType.Completed ||
                subTask.CompletedAt.HasValue)
            {
                throw new InvalidOperationException(
                    "Completed subtask cannot be updated.");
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
        public static void ValidateEditPermission(
                SubTaskEntity subTask,
                 TaskEntity task,
                int currentUserId,
                RoleType currentUserRole)
        {
            if (HasManagePermission(subTask, task, currentUserId, currentUserRole))
            {
                return;
            }

            throw new UnauthorizedAccessException(
                "You are not authorized to edit this subtask.");
        }

        public static void ValidateCreatePermission(
            TaskEntity task,
            int assignedToId,
            int currentUserId,
            RoleType currentUserRole)
        {
            if (HasParentTaskPermission(task, currentUserId, currentUserRole))
            {
                return;
            }

            throw new UnauthorizedAccessException(
                "You are not authorized to create a subtask for this task.");
        }

        public static void ValidateDeletePermission(
            SubTaskEntity subTask,
            TaskEntity task,
            int currentUserId,
            RoleType currentUserRole)
        {
            if (HasManagePermission(subTask, task, currentUserId, currentUserRole))
            {
                return;
            }

            throw new UnauthorizedAccessException(
                "You are not authorized to delete this subtask.");
        }

        private static bool HasManagePermission(
            SubTaskEntity subTask,
            TaskEntity task,
            int currentUserId,
            RoleType currentUserRole)
        {
            if (currentUserRole == RoleType.SuperAdmin)
            {
                return true;
            }

            if (subTask.AssignedById == currentUserId &&
                subTask.AssignedByRole == currentUserRole)
            {
                return true;
            }

            if (IsEmployeeAssignee(subTask.AssignedToId, currentUserId, currentUserRole))
            {
                return true;
            }

            return HasParentTaskPermission(task, currentUserId, currentUserRole);
        }

        private static bool HasParentTaskPermission(
            TaskEntity task,
            int currentUserId,
            RoleType currentUserRole)
        {
            if (currentUserRole == RoleType.SuperAdmin)
            {
                return true;
            }

            if (task.AssignedById == currentUserId &&
                task.AssignedByRole == currentUserRole)
            {
                return true;
            }

            // The primary task assignee is stored directly on the task. Do not
            // rely only on TaskAssignees, which contains additional assignees.
            if (task.AssignedToId == currentUserId)
            {
                return true;
            }

            return currentUserRole != RoleType.SuperAdmin &&
                task.TaskAssignees.Any(x => x.EmployeeId == currentUserId);
        }

        private static bool IsEmployeeAssignee(
            int assignedToId,
            int currentUserId,
            RoleType currentUserRole)
        {
            return currentUserRole != RoleType.SuperAdmin &&
                assignedToId == currentUserId;
        }



    }
}
