using DigiTask.Core.Entities;
using DigiTask.Core.Enum;

public class SubTaskActivityEntity
{
    public int Id { get; set; }

    public int SubTaskId { get; set; }
    public SubTaskEntity SubTask { get; set; } = null!;

    public SubTaskActivityType ActivityType { get; set; }

    public int ChangedById { get; set; }

    public RoleType ChangedByRole { get; set; }

    public EmployeeEntity ChangedBy { get; set; } = null!;

    // Add these
    public int? AssignedToId { get; set; }

    public EmployeeEntity? AssignedTo { get; set; }

    public string OldValue { get; set; } = string.Empty;

    public string NewValue { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}