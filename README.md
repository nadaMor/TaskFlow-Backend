# TaskFlow Backend

TaskFlow is an ASP.NET Core REST API for managing projects, tasks, users, and project members. This repository contains the backend only.

## Features

- User registration and login with JWT bearer authentication
- Project, task, user, and project-member endpoints
- Project-scoped roles and authorization
- Consistent `ProblemDetails` error responses
- Swagger UI in development

## Technology

- .NET 11 and ASP.NET Core
- Entity Framework Core 11 with SQL Server
- xUnit tests; integration tests use SQLite in memory

## Repository structure

```text
TaskFlow.API/             API host, controllers, and configuration
TaskFlow.Core/            Entities, DTOs, and enums
TaskFlow.Infrastructure/  EF Core data context and migrations
TaskFlow.Tests/           Unit and integration tests
```

## Prerequisites

- .NET 11 SDK
- A SQL Server instance for running the API
- EF Core CLI (`dotnet-ef`) to apply database migrations

## Configure

The API reads its SQL Server connection string from `ConnectionStrings:DefaultConnection` and JWT settings from `Jwt:Key`, `Jwt:Issuer`, and `Jwt:Audience`. Keep local values in .NET User Secrets rather than committing credentials:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=TaskFlowDb;Trusted_Connection=True;TrustServerCertificate=True;" --project TaskFlow.API\TaskFlow.API.csproj
dotnet user-secrets set "Jwt:Key" "REPLACE_WITH_A_RANDOM_SECRET_OF_AT_LEAST_32_BYTES" --project TaskFlow.API\TaskFlow.API.csproj
dotnet user-secrets set "Jwt:Issuer" "TaskFlow" --project TaskFlow.API\TaskFlow.API.csproj
dotnet user-secrets set "Jwt:Audience" "TaskFlowUsers" --project TaskFlow.API\TaskFlow.API.csproj
```

Replace the JWT key placeholder with a strong random value. Update the connection string for your SQL Server installation. User Secrets are loaded in the Development environment.

## Run the API

Run these commands from the repository root:

```powershell
dotnet restore TaskFlow.API\TaskFlow.API.csproj
dotnet run --project TaskFlow.API\TaskFlow.API.csproj --launch-profile http
```

The HTTP profile listens at `http://localhost:5167`. In Development, Swagger UI is available at `http://localhost:5167/swagger`.

## Database migrations

Install the EF Core CLI once if it is not already available:

```powershell
dotnet tool install --global dotnet-ef --version 11.0.1
```

Apply the existing migrations:

```powershell
dotnet ef database update --project TaskFlow.Infrastructure\TaskFlow.Infrastructure.csproj --startup-project TaskFlow.API\TaskFlow.API.csproj
```

## Tests

```powershell
dotnet test TaskFlow.Tests\TaskFlow.Tests.csproj
```

Integration tests use an in-memory SQLite database and a test-only JWT key; they do not require SQL Server.

## API overview

Registration and login are public. Other routes require `Authorization: Bearer <token>`.

| Resource | Routes |
| --- | --- |
| Authentication | `POST /api/auth/register`, `POST /api/auth/login` |
| Users | `/api/users` |
| Projects | `/api/projects` |
| Tasks | `/api/tasks` |
| Project members | `/api/projectmembers` |

Project and task access is restricted by project membership and role. The API returns errors using `application/problem+json`. See Swagger in Development for request and response schemas.
