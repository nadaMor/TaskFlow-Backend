
using Microsoft.EntityFrameworkCore;
using TaskFlow.Core.Entities;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.API.Services;

public class ProjectAuthorizationService
{
    private readonly ApplicationDbContext _context;

    public ProjectAuthorizationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> IsProjectMemberAsync(Guid userId, Guid projectId)
    {
        return await _context.ProjectMembers.AnyAsync(pm =>
            pm.UserId == userId && pm.ProjectId == projectId);
    }

    public async Task<bool> IsProjectManagerAsync(Guid userId, Guid projectId)
    {
        return await _context.ProjectMembers.AnyAsync(pm =>
            pm.UserId == userId &&
            pm.ProjectId == projectId &&
            pm.Role == ProjectRole.ProjectManager);
    }

    public Task<List<Guid>> GetManagedProjectIdsAsync(Guid userId)
    {
        return _context.ProjectMembers
            .Where(pm => pm.UserId == userId
                      && pm.Role == ProjectRole.ProjectManager)
            .Select(pm => pm.ProjectId)
            .ToListAsync();
    }
}
