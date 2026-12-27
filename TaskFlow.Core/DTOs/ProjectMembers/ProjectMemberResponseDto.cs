using TaskFlow.Core.Entities;

namespace TaskFlow.Core.DTOs.ProjectMembers;

public class ProjectMemberResponseDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public ProjectRole Role { get; set; }
    public DateTime JoinedAt { get; set; }
}
