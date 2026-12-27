
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Core.DTOs.Projects;
using TaskFlow.Core.Entities;
using TaskFlow.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using TaskFlow.API.Services;

namespace TaskFlow.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProjectsController : ApiControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ProjectAuthorizationService _authorizationService;

    public ProjectsController(
        ApplicationDbContext context,
        ProjectAuthorizationService authorizationService)
    {
        _context = context;
        _authorizationService = authorizationService;
    }

    [HttpGet]
    public async Task<IActionResult> GetProjects()
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var projects = await _context.Projects
            .Where(project => _context.ProjectMembers.Any(member =>
                member.ProjectId == project.Id && member.UserId == userId))
            .Select(project => new ProjectResponseDto
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                StartDate = project.StartDate,
                EndDate = project.EndDate,
                Status = project.Status,
                CreatedById = project.CreatedById,
                CreatedAt = project.CreatedAt
            })
            .ToListAsync();

        return Ok(projects);
    }

    // GET: api/projects/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetProject(Guid id)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var project = await _context.Projects.FindAsync(id);

        if(project==null)
            return NotFoundError("Projet introuvable.");

        if (!await _authorizationService.IsProjectMemberAsync(userId, id))
            return ForbiddenError("Vous devez être membre du projet pour le consulter.");

        return Ok(ToResponse(project));
    }

    // POST: api/projects
    [HttpPost]
    public async Task<IActionResult> CreateProject(CreateProjectDto dto)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        bool creatorExists = await _context.Users
            .AnyAsync(user => user.Id == userId);

        if (!creatorExists)
            return UnauthorizedError("L'utilisateur authentifié n'existe plus.");

        var project = new Project
        {
            Name = dto.Name,
            Description = dto.Description,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Status = dto.Status,
            CreatedById = userId
        };

        _context.Projects.Add(project);
        _context.ProjectMembers.Add(new ProjectMember
        {
            ProjectId = project.Id,
            UserId = userId,
            Role = ProjectRole.ProjectManager
        });
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetProject),
            new { id = project.Id }, ToResponse(project));
    }

    // PUT: api/projects/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateProject(Guid id, UpdateProjectDto updatedProject)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var project = await _context.Projects.FindAsync(id);

        if(project == null)
            return NotFoundError("Projet introuvable.");

        if (!await _authorizationService.IsProjectManagerAsync(userId, id))
            return ForbiddenError("Seul un Project Manager peut modifier ce projet.");

        project.Name = updatedProject.Name;
        project.Description = updatedProject.Description;
        project.StartDate = updatedProject.StartDate;
        project.EndDate = updatedProject.EndDate;
        project.Status = updatedProject.Status;

        await _context.SaveChangesAsync();

        return Ok(ToResponse(project));
    }

    // DELETE : api/projects/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteProject(Guid id)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var project = await _context.Projects.FindAsync(id);

        if(project == null)
            return NotFoundError("Projet introuvable.");

        if (!await _authorizationService.IsProjectManagerAsync(userId, id))
            return ForbiddenError("Seul un Project Manager peut archiver ce projet.");

        project.Status = ProjectStatus.Archived; // archivage plutôt que la suppression définitive pour conserver l'historique des projets
        
        await _context.SaveChangesAsync();

        return NoContent(); //204NoContent
    }

    private static ProjectResponseDto ToResponse(Project project)
    {
        return new ProjectResponseDto
        {
            Id = project.Id,
            Name = project.Name,
            Description = project.Description,
            StartDate = project.StartDate,
            EndDate = project.EndDate,
            Status = project.Status,
            CreatedById = project.CreatedById,
            CreatedAt = project.CreatedAt
        };
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        return Guid.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out userId);
    }
}
