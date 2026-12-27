using System.ComponentModel.DataAnnotations;
using TaskFlow.Core.Entities;

namespace TaskFlow.Core.DTOs.ProjectMembers;

public class AddProjectMemberDto
{
    [Required]
    public Guid ProjectId { get; set; }
    [Required]
    public Guid UserId { get; set; }
    public ProjectRole Role { get; set; } = ProjectRole.TeamMember;
}
