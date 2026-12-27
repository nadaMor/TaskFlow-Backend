
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Core.Entities;
using TaskFlow.Core.DTOs.Users;
using TaskFlow.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace TaskFlow.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class UsersController : ApiControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public UsersController(
        ApplicationDbContext context,
        IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    // GET: api/users
    [HttpGet]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _context.Users
            .Select(u => new UserResponseDto
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return Ok(users);
    }

    // GET: api/users/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetUserById(Guid id)
    {
        var user = await _context.Users.FindAsync(id);

        if (user == null)
            return NotFoundError("Utilisateur introuvable.");

        return Ok(ToResponseDto(user));
    }


    // PUT: api/users/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateUser(
        Guid id, UpdateUserDto dto)
    {
        if (!Guid.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var currentUserId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        if (id != currentUserId)
            return ForbiddenError("Vous ne pouvez modifier que votre propre compte.");

        var user = await _context.Users.FindAsync(id);

        if (user == null)
            return NotFoundError("Utilisateur introuvable.");

        var emailExists = await _context.Users
            .AnyAsync(u => u.Email == dto.Email && u.Id != id);

        if (emailExists)
            return ConflictError("Cette adresse e-mail est déjà utilisée.");

        user.FirstName = dto.FirstName;
        user.LastName = dto.LastName;
        user.Email = dto.Email;

        await _context.SaveChangesAsync();

        return Ok(ToResponseDto(user));
    }

    // DELETE: api/users/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        if (!Guid.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var currentUserId))
            return UnauthorizedError("Le jeton d'authentification est invalide.");

        if (id != currentUserId)
            return ForbiddenError("Vous ne pouvez supprimer que votre propre compte.");

        var user = await _context.Users.FindAsync(id);

        if (user == null)
            return NotFoundError("Utilisateur introuvable.");

        var hasProjects = await _context.Projects
            .AnyAsync(p => p.CreatedById == id);

        var hasMemberships = await _context.ProjectMembers
            .AnyAsync(pm => pm.UserId == id);

        var hasAssignedTasks = await _context.Tasks
            .AnyAsync(t => t.AssignedToId == id);

        if (hasProjects || hasMemberships || hasAssignedTasks)
            return ConflictError(
                "La suppression est impossible : cet utilisateur est encore lié à un projet ou à une tâche.");

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // Mapping Entity -> DTO
    private static UserResponseDto ToResponseDto(User user)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            CreatedAt = user.CreatedAt
        };
    }
}
