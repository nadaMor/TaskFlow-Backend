using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace TaskFlow.API.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected ObjectResult BadRequestError(string detail) =>
        CreateError(StatusCodes.Status400BadRequest, detail);

    protected ObjectResult UnauthorizedError(string detail) =>
        CreateError(StatusCodes.Status401Unauthorized, detail);

    protected ObjectResult ForbiddenError(string detail) =>
        CreateError(StatusCodes.Status403Forbidden, detail);

    protected ObjectResult NotFoundError(string detail) =>
        CreateError(StatusCodes.Status404NotFound, detail);

    protected ObjectResult ConflictError(string detail) =>
        CreateError(StatusCodes.Status409Conflict, detail);

    private ObjectResult CreateError(int statusCode, string detail)
    {
        var title = statusCode switch
        {
            StatusCodes.Status400BadRequest => "Requête invalide",
            StatusCodes.Status401Unauthorized => "Authentification requise",
            StatusCodes.Status403Forbidden => "Accès interdit",
            StatusCodes.Status404NotFound => "Ressource introuvable",
            StatusCodes.Status409Conflict => "Conflit",
            _ => "Erreur"
        };

        return Problem(
            statusCode: statusCode,
            title: title,
            detail: detail);
    }
}
