using System.ComponentModel.DataAnnotations;
using TaskFlow.Core.Entities;

namespace TaskFlow.Core.DTOs.Tasks;

public class UpdateTaskDto
{
    [Required]
    [StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;
    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public TaskFlow.Core.Entities.TaskStatus Status { get; set; } = TaskFlow.Core.Entities.TaskStatus.ToDo;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public Guid ProjectId { get; set; }
    public Guid? AssignedToId { get; set; }
}