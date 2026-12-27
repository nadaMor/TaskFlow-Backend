using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Core.Entities;
using TaskFlow.Core.DTOs.Users;

namespace TaskFlow.Tests.IntegrationTest;

public class UsersControllerTests
{
    [Fact]
    public async Task UserCannotUpdateAnotherAccount()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var caller = CreateUser("caller");
        var otherUser = CreateUser("other");

        await factory.SeedAsync(caller, otherUser);
        factory.AuthenticateAs(client, caller.Id);

        using var response = await client.PutAsJsonAsync(
            $"/api/users/{otherUser.Id}",
            new UpdateUserDto
            {
                FirstName = "Changed",
                LastName = "Account",
                Email = "changed@example.test"
            });

        var problem = await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.Forbidden);

        Assert.Equal("Accès interdit", problem.Title);

        var savedFirstName = await factory.ExecuteDbAsync(context =>
            context.Users
                .Where(user => user.Id == otherUser.Id)
                .Select(user => user.FirstName)
                .SingleAsync());

        Assert.Equal(otherUser.FirstName, savedFirstName);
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
}
