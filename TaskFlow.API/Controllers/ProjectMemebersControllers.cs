
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Core.DTOs.ProjectMembers;
using TaskFlow.Core.Entities;
using TaskFlow.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using TaskFlow.API.Services;

namespace TaskFlow.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProjectMembersController : ApiControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ProjectAuthorizationService _authorizationService;

    public ProjectMembersController(
        ApplicationDbContext context,
        ProjectAuthorizationService authorizationService)
    {
        _context = context;
        _authorizationService = authorizationService;
    }

    // GET: api/projectmembers
    [HttpGet]
    public async Task<IActionResult> GetProjectMembers()
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var managedProjectIds =
            await _authorizationService.GetManagedProjectIdsAsync(userId);

        if (managedProjectIds.Count == 0)
            return ForbiddenError(
                "Seuls les Project Managers peuvent consulter les membres de leurs projets.");

        var members = await _context.ProjectMembers
            .Where(pm => managedProjectIds.Contains(pm.ProjectId))
            .Select(pm => new ProjectMemberResponseDto
            {
                Id = pm.Id,
                ProjectId = pm.ProjectId,
                UserId = pm.UserId,
                Role = pm.Role,
                JoinedAt = pm.JoinedAt
            })
            .ToListAsync();

        return Ok(members);
    }

    // GET: api/projectmembers/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetProjectMember(Guid id)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var member = await _context.ProjectMembers.FindAsync(id);

        if (member == null)
            return NotFoundError("Membre de projet introuvable.");

        if (!await _authorizationService.IsProjectManagerAsync(
                userId, member.ProjectId))
            return ForbiddenError(
                "Seul un Project Manager peut gérer les membres du projet.");

        return Ok(ToResponse(member));
    }

    // POST: api/projectmembers
    [HttpPost]
    public async Task<IActionResult> AddMember(AddProjectMemberDto dto)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        bool projectExists = await _context.Projects
            .AnyAsync(p => p.Id == dto.ProjectId);

        if (!projectExists)
            return NotFoundError("Projet introuvable.");

        if (!await _authorizationService.IsProjectManagerAsync(
                userId, dto.ProjectId))
            return ForbiddenError(
                "Seul un Project Manager peut gérer les membres du projet.");

        bool userExists = await _context.Users
            .AnyAsync(u => u.Id == dto.UserId);

        if (!userExists)
            return NotFoundError("Utilisateur introuvable.");

        if (!Enum.IsDefined(typeof(ProjectRole), dto.Role))
            return BadRequestError("Le rôle fourni est invalide.");

        bool alreadyMember = await _context.ProjectMembers
            .AnyAsync(pm => pm.ProjectId == dto.ProjectId
                         && pm.UserId == dto.UserId);

        if (alreadyMember)
            return ConflictError("Cet utilisateur est déjà membre du projet.");

        var member = new ProjectMember
        {
            ProjectId = dto.ProjectId,
            UserId = dto.UserId,
            Role = dto.Role
        };

        _context.ProjectMembers.Add(member);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetProjectMember),
            new { id = member.Id }, ToResponse(member));
    }

    // PUT: api/projectmembers/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateMember(Guid id, UpdateProjectMemberDto updatedMember)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var member = await _context.ProjectMembers.FindAsync(id);

        if (member == null)
            return NotFoundError("Membre de projet introuvable.");

        if (!await _authorizationService.IsProjectManagerAsync(
                userId, member.ProjectId))
            return ForbiddenError(
                "Seul un Project Manager peut gérer les membres du projet.");

        if (!Enum.IsDefined(typeof(ProjectRole), updatedMember.Role))
            return BadRequestError("Le rôle fourni est invalide.");

        member.Role = updatedMember.Role;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/projectmembers/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> RemoveMember(Guid id)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var member = await _context.ProjectMembers.FindAsync(id);

        if (member == null)
            return NotFoundError("Membre de projet introuvable.");

        if (!await _authorizationService.IsProjectManagerAsync(
                userId, member.ProjectId))
            return ForbiddenError(
                "Seul un Project Manager peut gérer les membres du projet.");

        _context.ProjectMembers.Remove(member);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private static ProjectMemberResponseDto ToResponse(ProjectMember member)
    {
        return new ProjectMemberResponseDto
        {
            Id = member.Id,
            ProjectId = member.ProjectId,
            UserId = member.UserId,
            Role = member.Role,
            JoinedAt = member.JoinedAt
        };
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        return Guid.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out userId);
    }
}
