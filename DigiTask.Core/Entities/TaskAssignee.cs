namespace DigiTask.Core.Entities
{
    public class TaskAssignee
    {
        public int Id { get; set; }

        public int TaskId { get; set; }
        public TaskEntity Task { get; set; } = null!;

        public int EmployeeId { get; set; }
        public EmployeeEntity Employee { get; set; } = null!;
    }
}