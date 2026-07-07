namespace DigiTask.Core.Entities
{
    public class TaskAttachment
    {
        public int Id { get; set; }

        public int TaskEntityId { get; set; }

        public string FileName { get; set; } = string.Empty;

        public string FilePath { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public TaskEntity TaskEntity { get; set; } = null!;
    }
}