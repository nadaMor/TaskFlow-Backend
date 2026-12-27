using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Core.DTOs.Tasks;
using TaskFlow.Core.Entities;

namespace TaskFlow.Tests.IntegrationTest;

public class TasksControllerTests
{
    [Fact]
    public async Task AssignedMemberCanChangeOnlyTaskStatus()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var manager = CreateUser("manager");
        var assignee = CreateUser("assignee");
        var project = CreateProject(manager.Id);
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Original task",
            ProjectId = project.Id,
            AssignedToId = assignee.Id
        };

        await factory.SeedAsync(
            manager,
            assignee,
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
                UserId = assignee.Id,
                Role = ProjectRole.TeamMember
            },
            task);
        factory.AuthenticateAs(client, assignee.Id);

        using var statusResponse = await client.PatchAsJsonAsync(
            $"/api/tasks/{task.Id}/status",
            new { status = (int)TaskFlow.Core.Entities.TaskStatus.InProgress });

        Assert.Equal(HttpStatusCode.NoContent, statusResponse.StatusCode);

        using var updateResponse = await client.PutAsJsonAsync(
            $"/api/tasks/{task.Id}",
            new
            {
                title = "Changed by assignee",
                description = string.Empty,
                dueDate = (DateTime?)null,
                status = (int)TaskFlow.Core.Entities.TaskStatus.Done,
                priority = (int)TaskPriority.Medium,
                projectId = project.Id,
                assignedToId = assignee.Id
            });

        var problem = await ApiProblemAssertions.AssertProblemAsync(
            updateResponse, HttpStatusCode.Forbidden);

        Assert.Equal("Accès interdit", problem.Title);
        var savedStatus = await factory.ExecuteDbAsync(context =>
            context.Tasks
                .Where(savedTask => savedTask.Id == task.Id)
                .Select(savedTask => savedTask.Status)
                .SingleAsync());

        Assert.Equal(
            TaskFlow.Core.Entities.TaskStatus.InProgress, savedStatus);
    }

    [Fact]
    public async Task UnassignedMemberCannotChangeTaskStatus()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var manager = CreateUser("manager");
        var assignee = CreateUser("assignee");
        var otherMember = CreateUser("other");
        var project = CreateProject(manager.Id);
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = "Assigned task",
            ProjectId = project.Id,
            AssignedToId = assignee.Id
        };

        await factory.SeedAsync(
            manager,
            assignee,
            otherMember,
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
                UserId = assignee.Id,
                Role = ProjectRole.TeamMember
            },
            new ProjectMember
            {
                ProjectId = project.Id,
                UserId = otherMember.Id,
                Role = ProjectRole.TeamMember
            },
            task);
        factory.AuthenticateAs(client, otherMember.Id);

        using var response = await client.PatchAsJsonAsync(
            $"/api/tasks/{task.Id}/status",
            new { status = (int)TaskFlow.Core.Entities.TaskStatus.Done });

        await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ManagerCanCreateTask()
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

        using var response = await client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskDto
            {
                Title = "New task",
                ProjectId = project.Id
            });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task ManagerCannotAssignTaskToNonMember()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var manager = CreateUser("manager");
        var nonMember = CreateUser("nonmember");
        var project = CreateProject(manager.Id);

        await factory.SeedAsync(
            manager,
            nonMember,
            project,
            new ProjectMember
            {
                ProjectId = project.Id,
                UserId = manager.Id,
                Role = ProjectRole.ProjectManager
            });
        factory.AuthenticateAs(client, manager.Id);

        using var response = await client.PostAsJsonAsync(
            "/api/tasks",
            new CreateTaskDto
            {
                Title = "Task with invalid assignee",
                ProjectId = project.Id,
                AssignedToId = nonMember.Id
            });

        var problem = await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.BadRequest);

        Assert.Equal("Requête invalide", problem.Title);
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
            StartDate = DateTime.UtcNow,
            CreatedById = creatorId
        };
    }
}