using DigiTask.Application.DTOs;

namespace DigiTask.Application.DTOs
{
    public class TaskWithSubTasksDto
    {
        public int Id { get; set; }

        public string TaskName { get; set; } = string.Empty;

        public string? WorkedTime { get; set; }
        public string? WorkingHours { get; set; }

        public List<SubTaskDto> SubTasks { get; set; } = new();
    }
}