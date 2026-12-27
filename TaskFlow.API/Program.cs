
using Microsoft.EntityFrameworkCore;
using TaskFlow.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using TaskFlow.Core.Entities;
using Microsoft.AspNetCore.Identity;
using TaskFlow.API.Services;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>(); //service qui permet de hacher les mdps
builder.Services.AddControllers(); //enregistrer les services de l'app
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var problem = new ValidationProblemDetails(context.ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Requête invalide",
            Detail = "Un ou plusieurs champs sont invalides.",
            Instance = context.HttpContext.Request.Path
        };

        return new BadRequestObjectResult(problem)
        {
            ContentTypes = { "application/problem+json" }
        };
    };
});

//configurer EntityFramework Core pour utiliser SQL Server 
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    //indique a EntityFramework Core que notre bd utilise SQL Server
    options.UseSqlServer(
        //récupère la chaine de cnx de appsettings.json
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT Key is missing.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme =
        JwtBearerDefaults.AuthenticationScheme;

    options.DefaultChallengeScheme =
        JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,

        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],

        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey))
    };

    options.Events = new JwtBearerEvents
    {
        OnChallenge = async context =>
        {
            context.HandleResponse();
            await ApiProblemDetailsWriter.WriteAsync(
                context.HttpContext, new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Authentification requise",
                    Detail = "Une authentification valide est nécessaire.",
                    Instance = context.Request.Path
                },
                context.HttpContext.RequestAborted);
        },
        OnForbidden = async context =>
        {
            await ApiProblemDetailsWriter.WriteAsync(
                context.HttpContext, new ProblemDetails
                {
                    Status = StatusCodes.Status403Forbidden,
                    Title = "Accès interdit",
                    Detail = "Vous n'êtes pas autorisé à accéder à cette ressource.",
                    Instance = context.Request.Path
                },
                context.HttpContext.RequestAborted);
        }
    };
});

builder.Services.AddAuthorization();
builder.Services.AddScoped<ProjectAuthorizationService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(async statusCodeContext =>
{
    var response = statusCodeContext.HttpContext.Response;
    var (title, detail) = response.StatusCode switch
    {
        StatusCodes.Status400BadRequest =>
            ("Requête invalide", "La requête ne peut pas être traitée."),
        StatusCodes.Status401Unauthorized =>
            ("Authentification requise", "Une authentification valide est nécessaire."),
        StatusCodes.Status403Forbidden =>
            ("Accès interdit", "Vous n'êtes pas autorisé à accéder à cette ressource."),
        StatusCodes.Status404NotFound =>
            ("Ressource introuvable", "La ressource demandée est introuvable."),
        StatusCodes.Status409Conflict =>
            ("Conflit", "La requête entre en conflit avec l'état actuel de la ressource."),
        StatusCodes.Status500InternalServerError =>
            ("Erreur interne du serveur", "Une erreur inattendue est survenue."),
        _ => ("Erreur HTTP", "La requête n'a pas pu être traitée.")
    };

    await ApiProblemDetailsWriter.WriteAsync(
        statusCodeContext.HttpContext, new ProblemDetails
        {
            Status = response.StatusCode,
            Title = title,
            Detail = detail,
            Instance = statusCodeContext.HttpContext.Request.Path
        },
        statusCodeContext.HttpContext.RequestAborted);
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program
{
}
