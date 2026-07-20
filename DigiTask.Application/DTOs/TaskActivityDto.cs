public class TaskActivityDto
{
    public int Id { get; set; }

    public TaskActivityType ActivityType { get; set; }

    public int ChangedById { get; set; }

    public string ChangedByName { get; set; } = string.Empty;

    public int? AssignedToId { get; set; }

    public string? AssignedToName { get; set; }

    public string? OldValue { get; set; }

    public string? NewValue { get; set; }

    public DateTime CreatedAt { get; set; }
}