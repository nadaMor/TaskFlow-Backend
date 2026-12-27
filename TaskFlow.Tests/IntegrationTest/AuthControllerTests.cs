using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using TaskFlow.Core.Entities;

namespace TaskFlow.Tests.IntegrationTest;

public class AuthControllerTests
{
    [Fact]
    public async Task InvalidRegistrationReturnsProblemDetails400()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();

        using var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { });

        var problem = await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.BadRequest);

        Assert.Equal("Requête invalide", problem.Title);
    }

    [Fact]
    public async Task DuplicateRegistrationReturnsProblemDetails409()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var registration = new
        {
            firstName = "Ada",
            lastName = "Lovelace",
            email = "ada@example.test",
            password = "strong-password-123"
        };

        using var firstResponse = await client.PostAsJsonAsync(
            "/api/auth/register", registration);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        using var duplicateResponse = await client.PostAsJsonAsync(
            "/api/auth/register", registration);

        var problem = await ApiProblemAssertions.AssertProblemAsync(
            duplicateResponse, HttpStatusCode.Conflict);

        Assert.Equal("Conflit", problem.Title);
    }

    [Fact]
    public async Task ProtectedEndpointWithoutTokenReturnsProblemDetails401()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();

        using var response = await client.GetAsync("/api/projects");

        var problem = await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.Unauthorized);

        Assert.Equal("Authentification requise", problem.Title);
    }

    [Fact]
    public async Task UnmatchedRouteReturnsProblemDetails404()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();

        using var response = await client.GetAsync("/route-inconnue");

        var problem = await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.NotFound);

        Assert.Equal("Ressource introuvable", problem.Title);
    }

    [Fact]
    public async Task LoginWithIncorrectPasswordReturnsProblemDetails401()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var user = CreateUserWithPassword("correct-password");
        await factory.SeedAsync(user);

        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = user.Email, password = "incorrect-password" });

        var problem = await ApiProblemAssertions.AssertProblemAsync(
            response, HttpStatusCode.Unauthorized);

        Assert.Equal("Authentification requise", problem.Title);
    }

    [Fact]
    public async Task LoginWithCorrectCredentialsReturnsJwt()
    {
        using var factory = new TaskFlowApiFactory();
        using var client = factory.CreateInitializedClient();
        var user = CreateUserWithPassword("correct-password");
        await factory.SeedAsync(user);

        using var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email = user.Email, password = "correct-password" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
        var token = document.RootElement.GetProperty("token").GetString();

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Equal(
            user.Id.ToString(),
            document.RootElement.GetProperty("user")
                .GetProperty("id").GetString());
    }

    private static User CreateUserWithPassword(string password)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Ada",
            LastName = "Lovelace",
            Email = "ada@example.test"
        };
        user.PasswordHash = new PasswordHasher<User>()
            .HashPassword(user, password);

        return user;
    }
}