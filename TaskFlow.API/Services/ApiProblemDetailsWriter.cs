using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace TaskFlow.API.Services;

public static class ApiProblemDetailsWriter
{
    private static readonly JsonSerializerOptions SerializerOptions =
        new(JsonSerializerDefaults.Web);

    public static Task WriteAsync(
        HttpContext context,
        ProblemDetails problem,
        CancellationToken cancellationToken = default)
    {
        context.Response.StatusCode =
            problem.Status ?? StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";

        return JsonSerializer.SerializeAsync(
            context.Response.Body,
            problem,
            SerializerOptions,
            cancellationToken);
    }
}
