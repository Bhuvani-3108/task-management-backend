using DigiTask.Core.Entities;
using DigiTask.Core.Enum;

public class TaskActivityEntity
{
    public int Id { get; set; }

    public int TaskId { get; set; }
    public TaskEntity Task { get; set; } = null!;

    public TaskActivityType ActivityType { get; set; }

    public string? OldValue { get; set; }

    public string? NewValue { get; set; }

    public int ChangedById { get; set; }

    public RoleType ChangedByRole { get; set; }

    public EmployeeEntity ChangedBy { get; set; } = null!;

    public int? AssignedToId { get; set; }
    public EmployeeEntity? AssignedTo { get; set; }

    public DateTime CreatedAt { get; set; }
}