using DigiTask.Application.DTOs;
public class TaskWithSubTasksDto
{
    public int Id { get; set; }

    public string TaskName { get; set; } = string.Empty;

    public List<SubTaskDto> SubTasks { get; set; } = new();
}