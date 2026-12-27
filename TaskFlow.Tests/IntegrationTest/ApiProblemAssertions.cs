using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace TaskFlow.Tests.IntegrationTest;

internal static class ApiProblemAssertions
{
    public static async Task<ProblemDetails> AssertProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problem);
        Assert.Equal((int)expectedStatus, problem.Status);
        Assert.False(string.IsNullOrWhiteSpace(problem.Title));

        return problem;
    }
}
