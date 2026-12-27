using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Core.DTOs.Projects;
using TaskFlow.Core.Entities;

namespace TaskFlow.Tests.IntegrationTest;

public class ProjectsControllerTests
{
    [Fact]
    public async Task NonMemberCannotReadProject()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var manager = CreateUser("manager");
        var outsider = CreateUser("outsider");
        var project = CreateProject(manager.Id);
        var managerMembership = new ProjectMember
        {
            ProjectId = project.Id,
            UserId = manager.Id,
            Role = ProjectRole.ProjectManager
        };

        await factory.SeedAsync(manager, outsider, project, managerMembership);
        factory.AuthenticateAs(client, outsider.Id);

        using var response = await client.GetAsync($"/api/projects/{project.Id}");

        var problem = await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.Forbidden);

        Assert.Equal("Accès interdit", problem.Title);
    }

    [Fact]
    public async Task ProjectCreatorIsAddedAsManagerFromTokenIdentity()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var creator = CreateUser("creator");
        var forgedCreatorId = Guid.NewGuid();

        await factory.SeedAsync(creator);
        factory.AuthenticateAs(client, creator.Id);

        using var response = await client.PostAsJsonAsync(
            "/api/projects",
            new
            {
                name = "TaskFlow",
                description = "Project created in integration test",
                startDate = DateTime.UtcNow,
                createdById = forgedCreatorId
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var projectResponse =
            await response.Content.ReadFromJsonAsync<ProjectResponseDto>();
        Assert.NotNull(projectResponse);
        var projectId = projectResponse!.Id;

        var result = await factory.ExecuteDbAsync(async context =>
        {
            var project = await context.Projects.FindAsync(projectId);
            var membership = await context.ProjectMembers.SingleAsync(
                member => member.ProjectId == projectId);

            return (project!.CreatedById, membership.UserId, membership.Role);
        });

        Assert.Equal(creator.Id, result.CreatedById);
        Assert.Equal(creator.Id, result.UserId);
        Assert.Equal(ProjectRole.ProjectManager, result.Role);
    }

    [Fact]
    public async Task ManagerCanUpdateProject()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var manager = CreateUser("manager");
        var project = CreateProject(manager.Id);

        await factory.SeedAsync(
            manager,
            project,
            new ProjectMember
            {
                ProjectId = project.Id,
                UserId = manager.Id,
                Role = ProjectRole.ProjectManager
            });
        factory.AuthenticateAs(client, manager.Id);

        using var response = await client.PutAsJsonAsync(
            $"/api/projects/{project.Id}",
            new UpdateProjectDto
            {
                Name = "Updated project",
                Description = "Updated description",
                StartDate = DateTime.UtcNow
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var savedName = await factory.ExecuteDbAsync(context =>
            context.Projects
                .Where(savedProject => savedProject.Id == project.Id)
                .Select(savedProject => savedProject.Name)
                .SingleAsync());

        Assert.Equal("Updated project", savedName);
    }

    [Fact]
    public async Task TeamMemberCannotUpdateProject()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var manager = CreateUser("manager");
        var member = CreateUser("member");
        var project = CreateProject(manager.Id);

        await factory.SeedAsync(
            manager,
            member,
            project,
            new ProjectMember
            {
                ProjectId = project.Id,
                UserId = manager.Id,
                Role = ProjectRole.ProjectManager
            },
            new ProjectMember
            {
                ProjectId = project.Id,
                UserId = member.Id,
                Role = ProjectRole.TeamMember
            });
        factory.AuthenticateAs(client, member.Id);

        using var response = await client.PutAsJsonAsync(
            $"/api/projects/{project.Id}",
            new UpdateProjectDto
            {
                Name = "Unauthorized update",
                StartDate = DateTime.UtcNow
            });

        await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UnauthenticatedUserCannotCreateProject()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();

        using var response = await client.PostAsJsonAsync(
            "/api/projects",
            new
            {
                name = "Unauthorized project",
                description = string.Empty,
                startDate = DateTime.UtcNow
            });

        await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.Unauthorized);
    }

    private static User CreateUser(string suffix)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = suffix,
            Email = $"{suffix}@example.test",
            PasswordHash = "not-used"
        };
    }

    private static Project CreateProject(Guid creatorId)
    {
        return new Project
        {
            Id = Guid.NewGuid(),
            Name = "Private project",
            Description = string.Empty,
            StartDate = DateTime.UtcNow,
            CreatedById = creatorId
        };
    }
}