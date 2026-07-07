namespace DigiTask.Application.DTOs
{
    public class TaskAttachmentDto
    {
        public int Id { get; set; }

        public string FileName { get; set; } = string.Empty;

        public string FilePath { get; set; } = string.Empty;
    }
}