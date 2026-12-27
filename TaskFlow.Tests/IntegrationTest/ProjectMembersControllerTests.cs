using System.Net;
using System.Net.Http.Json;
using TaskFlow.Core.Entities;

namespace TaskFlow.Tests.IntegrationTest;

public class ProjectMembersControllerTests
{
    [Fact]
    public async Task InvalidRoleReturnsProblemDetails400()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var manager = CreateUser("manager");
        var invitee = CreateUser("invitee");
        var project = CreateProject(manager.Id);
        var membership = new ProjectMember
        {
            ProjectId = project.Id,
            UserId = manager.Id,
            Role = ProjectRole.ProjectManager
        };

        await factory.SeedAsync(manager, invitee, project, membership);
        factory.AuthenticateAs(client, manager.Id);

        using var response = await client.PostAsJsonAsync(
            "/api/projectmembers",
            new
            {
                projectId = project.Id,
                userId = invitee.Id,
                role = 99
            });

        var problem = await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.BadRequest);

        Assert.Equal("Requête invalide", problem.Title);
    }

    [Fact]
    public async Task DuplicateMembershipReturnsProblemDetails409()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var manager = CreateUser("manager");
        var member = CreateUser("member");
        var project = CreateProject(manager.Id);
        var managerMembership = new ProjectMember
        {
            ProjectId = project.Id,
            UserId = manager.Id,
            Role = ProjectRole.ProjectManager
        };
        var existingMembership = new ProjectMember
        {
            ProjectId = project.Id,
            UserId = member.Id,
            Role = ProjectRole.TeamMember
        };

        await factory.SeedAsync(
            manager, member, project, managerMembership, existingMembership);
        factory.AuthenticateAs(client, manager.Id);

        using var response = await client.PostAsJsonAsync(
            "/api/projectmembers",
            new { projectId = project.Id, userId = member.Id });

        var problem = await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.Conflict);

        Assert.Equal("Conflit", problem.Title);
    }

    [Fact]
    public async Task NonManagerCannotAddMember()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var manager = CreateUser("manager");
        var member = CreateUser("member");
        var invitee = CreateUser("invitee");
        var project = CreateProject(manager.Id);

        await factory.SeedAsync(
            manager,
            member,
            invitee,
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

        using var response = await client.PostAsJsonAsync(
            "/api/projectmembers",
            new { projectId = project.Id, userId = invitee.Id });

        var problem = await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.Forbidden);

        Assert.Equal("Accès interdit", problem.Title);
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