
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Core.DTOs.Tasks;
using TaskFlow.Core.Entities;
using TaskFlow.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using TaskFlow.API.Services;

namespace TaskFlow.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TasksController : ApiControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ProjectAuthorizationService _authorizationService;

    public TasksController(
        ApplicationDbContext context,
        ProjectAuthorizationService authorizationService)
    {
        _context = context;
        _authorizationService = authorizationService;
    }

    // GET: api/tasks
    [HttpGet]
    public async Task<IActionResult> GetTasks()
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var tasks = await _context.Tasks
            .Where(task => _context.ProjectMembers.Any(member =>
                member.ProjectId == task.ProjectId && member.UserId == userId))
            .Select(t => new TaskResponseDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status,
                Priority = t.Priority,
                DueDate = t.DueDate,
                ProjectId = t.ProjectId,
                AssignedToId = t.AssignedToId,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync();

        return Ok(tasks);
    }

    // GET: api/tasks/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetTask(Guid id)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var task = await _context.Tasks.FindAsync(id);

        if (task == null)
            return NotFoundError("Tâche introuvable.");

        if (!await _authorizationService.IsProjectMemberAsync(
                userId, task.ProjectId))
            return ForbiddenError("Vous devez être membre du projet pour consulter ses tâches.");

        return Ok(ToResponse(task));
    }

    // POST: api/tasks
    [HttpPost]
    public async Task<IActionResult> CreateTask(CreateTaskDto dto)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        bool projectExists = await _context.Projects
            .AnyAsync(p => p.Id == dto.ProjectId);

        if (!projectExists)
            return NotFoundError("Projet introuvable.");

        if (!await _authorizationService.IsProjectManagerAsync(
                userId, dto.ProjectId))
            return ForbiddenError("Seul un Project Manager peut gérer les tâches du projet.");

        if (dto.AssignedToId.HasValue)
        {
            bool userExists = await _context.Users
                .AnyAsync(u => u.Id == dto.AssignedToId.Value);

            if (!userExists)
                return NotFoundError("Utilisateur assigné introuvable.");

            bool isMember = await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == dto.ProjectId
                            && pm.UserId == dto.AssignedToId.Value);

            if (!isMember)
                return BadRequestError(
                    "L'utilisateur assigné doit être membre du projet.");
        }

        var task = new TaskItem
        {
            Title = dto.Title,
            Description = dto.Description,
            DueDate = dto.DueDate,
            Status = dto.Status,
            Priority = dto.Priority,
            ProjectId = dto.ProjectId,
            AssignedToId = dto.AssignedToId
        };

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetTask), new { id = task.Id }, ToResponse(task));
    }

    // PUT: api/tasks/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateTask(Guid id, UpdateTaskDto updatedTask)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var task = await _context.Tasks.FindAsync(id);

        if (task == null)
            return NotFoundError("Tâche introuvable.");

        if (!await _authorizationService.IsProjectManagerAsync(
                userId, task.ProjectId))
            return ForbiddenError("Seul un Project Manager peut gérer les tâches du projet.");

        bool projectExists = await _context.Projects
            .AnyAsync(p => p.Id == updatedTask.ProjectId);

        if (!projectExists)
            return NotFoundError("Projet introuvable.");

        if (!await _authorizationService.IsProjectManagerAsync(
                userId, updatedTask.ProjectId))
            return ForbiddenError(
                "Vous devez être Project Manager des deux projets pour déplacer cette tâche.");

        if (updatedTask.AssignedToId.HasValue)
        {
            bool userExists = await _context.Users
                .AnyAsync(u => u.Id == updatedTask.AssignedToId.Value);

            if (!userExists)
                return NotFoundError("Utilisateur assigné introuvable.");

            bool isMember = await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == updatedTask.ProjectId
                            && pm.UserId == updatedTask.AssignedToId.Value);

            if (!isMember)
                return BadRequestError(
                    "L'utilisateur assigné doit être membre du projet.");
        }

        task.Title = updatedTask.Title;
        task.Description = updatedTask.Description;
        task.Status = updatedTask.Status;
        task.Priority = updatedTask.Priority;
        task.DueDate = updatedTask.DueDate;
        task.ProjectId = updatedTask.ProjectId;
        task.AssignedToId = updatedTask.AssignedToId;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // PATCH: api/tasks/{id}/status
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateTaskStatus(
        Guid id, UpdateTaskStatusDto dto)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var task = await _context.Tasks.FindAsync(id);

        if (task == null)
            return NotFoundError("Tâche introuvable.");

        bool isManager = await _authorizationService.IsProjectManagerAsync(
            userId, task.ProjectId);

        bool isAssignedMember = task.AssignedToId == userId
            && await _authorizationService.IsProjectMemberAsync(
                userId, task.ProjectId);

        if (!isManager && !isAssignedMember)
            return ForbiddenError(
                "Seul un Project Manager ou le membre assigné peut modifier le statut.");

        if (!Enum.IsDefined(
                typeof(TaskFlow.Core.Entities.TaskStatus), dto.Status))
            return BadRequestError("Le statut fourni est invalide.");

        task.Status = dto.Status;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/tasks/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteTask(Guid id)
    {
        if (!TryGetCurrentUserId(out var userId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        var task = await _context.Tasks.FindAsync(id);

        if (task == null)
            return NotFoundError("Tâche introuvable.");

        if (!await _authorizationService.IsProjectManagerAsync(
                userId, task.ProjectId))
            return ForbiddenError("Seul un Project Manager peut gérer les tâches du projet.");

        _context.Tasks.Remove(task);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        return Guid.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out userId);
    }

    private static TaskResponseDto ToResponse(TaskItem task)
    {
        return new TaskResponseDto
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            DueDate = task.DueDate,
            Status = task.Status,
            Priority = task.Priority,
            ProjectId = task.ProjectId,
            AssignedToId = task.AssignedToId,
            CreatedAt = task.CreatedAt
        };
    }
}
