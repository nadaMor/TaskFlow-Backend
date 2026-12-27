using TaskFlow.Core.Entities;

namespace TaskFlow.Core.DTOs.Projects;

public class ProjectResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public ProjectStatus Status { get; set; }
    public Guid CreatedById { get; set; }
    public DateTime CreatedAt { get; set; }
}