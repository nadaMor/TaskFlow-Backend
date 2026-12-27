using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TaskFlow.API.Services;

namespace TaskFlow.Tests.UnitTest;

public class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task HandlerReturnsGeneric500WithoutExposingException()
    {
        var context = new DefaultHttpContext();
        await using var responseBody = new MemoryStream();
        using var services = new ServiceCollection()
            .AddLogging()
            .BuildServiceProvider();
        context.Response.Body = responseBody;
        context.RequestServices = services;
        var handler = new GlobalExceptionHandler(
            NullLogger<GlobalExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(
            context,
            new InvalidOperationException("database secret"),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError,
            context.Response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            context.Response.ContentType);

        responseBody.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            responseBody,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.NotNull(problem);
        Assert.Equal("Erreur interne du serveur", problem.Title);
        Assert.Equal("Une erreur inattendue est survenue.", problem.Detail);
        Assert.DoesNotContain("database secret", problem.Detail);
    }
}
