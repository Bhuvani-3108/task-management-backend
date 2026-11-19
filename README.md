# DigiTask Backend

DigiTask Backend is a .NET 8 ASP.NET Core Web API for authentication, dashboards, employees, tasks, subtasks, permissions, and notifications. It uses Entity Framework Core with MySQL for persistence and SignalR for real-time notifications.

## Features

- REST API for authentication and refresh tokens
- Employee and team management
- Task, subtask, assignee, attachment, and activity management
- Dashboard summaries and performance data
- Role and permission management
- Notification APIs and the `/notificationHub` SignalR hub
- JWT authentication and authorization policies
- EF Core migrations and startup database migration
- Swagger UI in the Development environment

## Technology

- .NET 8 / ASP.NET Core
- Entity Framework Core 8
- Pomelo MySQL provider
- MySQL
- JWT bearer authentication
- SignalR
- Swagger / Swashbuckle

## Solution structure

```text
DigiTask.Api/             ASP.NET Core host, controllers, middleware, configuration
DigiTask.Application/     Use cases, DTOs, validation, and application interfaces
DigiTask.Core/            Domain entities, enums, options, and mappings
DigiTask.Infrastructure/  EF Core, migrations, repositories, services, and SignalR hub
DigiTask.Api.sln          Solution file
```

The API controllers are under `DigiTask.Api/Controllers`. Database migrations are under `DigiTask.Infrastructure/Migrations`.

## Requirements

- .NET 8 SDK
- MySQL server reachable from the API host
- EF Core CLI (`dotnet-ef`) if creating or applying migrations manually

## Configure the database and secrets

The API reads its configuration from `DigiTask.Api/appsettings.json`, environment-specific settings, and environment variables. Configure at least:

- `ConnectionStrings:DefaultConnection` — MySQL server, database, and credentials
- `Jwt:Key` — a secure signing key
- `Jwt:Issuer` and `Jwt:Audience`
- Email settings if email features are used

Do not commit production credentials or signing keys. Use IIS environment variables or another protected configuration source for production overrides. For example, ASP.NET Core environment variables use double underscores:

```text
ConnectionStrings__DefaultConnection
Jwt__Key
Jwt__Issuer
Jwt__Audience
```

The current connection string defaults to a MySQL server at `localhost`; update it for the machine or managed database that will host production data.

## Setup and run locally

Start MySQL and configure the connection string, then open PowerShell in the `task-management-backend` directory:

```powershell
dotnet restore DigiTask.Api.sln
dotnet run --project DigiTask.Api --launch-profile https
```

The API applies pending EF Core migrations when it starts. To build without starting the API:

```powershell
dotnet build DigiTask.Api.sln
```

The HTTPS launch profile uses `https://localhost:7029` and `http://localhost:5275`. In Development, Swagger UI is available at:

```text
https://localhost:7029/swagger
```

The frontend's local `.env` should point to the API, for example:

```dotenv
VITE_API_URL=https://localhost:7029/api/
```

Trust the local ASP.NET Core HTTPS development certificate if the browser reports a certificate error:

```powershell
dotnet dev-certs https --trust
```

## Database migrations

The API calls `Database.MigrateAsync()` during startup. When the deployed API starts, it applies pending migrations from the migration assemblies to the configured database. The database must be reachable and the configured database user must have permission to change the schema. A migration failure stops API startup.

Run the following commands from the `task-management-backend` directory. Install the EF CLI once, or update it if you already have a different major version. Match the tool version to this project's EF Core 8 packages:

```powershell
dotnet tool install --global dotnet-ef --version 8.0.27
```

If `dotnet-ef` is already installed, update it instead:

```powershell
dotnet tool update --global dotnet-ef --version 8.0.27
```

Create a migration after changing the EF Core model. Replace `AddExampleChange` with a descriptive migration name:

```powershell
dotnet ef migrations add AddExampleChange --project DigiTask.Infrastructure --startup-project DigiTask.Api --output-dir Migrations
```

Apply migrations manually to the configured database when needed:

```powershell
dotnet ef database update --project DigiTask.Infrastructure --startup-project DigiTask.Api
```

Normally, running `dotnet run --project DigiTask.Api --launch-profile https` applies pending migrations automatically, so `database update` is optional for local startup. Commit the generated migration files and model snapshot, then deploy the updated API. Do not ignore the `Migrations` source folder; it is required for deployments. EF creates and maintains the `__EFMigrationsHistory` table in the database.

For production, back up the database and review migration SQL before deploying schema changes. Avoid running multiple API instances that attempt migrations at the same time unless deployment/startup is coordinated.

## Build and publish

```powershell
dotnet build DigiTask.Api.sln
dotnet publish DigiTask.Api/DigiTask.Api.csproj -c Release -o publish
```

For IIS hosting, install the .NET 8 ASP.NET Core Hosting Bundle on the server and deploy the published output. Set `ASPNETCORE_ENVIRONMENT` to `Production` and configure the required production settings securely. Configure IIS bindings, HTTPS, and routing for the API and `/notificationHub`; enable WebSocket Protocol if using SignalR. Keep Swagger disabled in Production unless it is intentionally secured and enabled.

## CORS

The API permits the local development origins and `https://tms.digiadss.com` / `https://www.tms.digiadss.com` in `DigiTask.Api/Program.cs`. `ClientApp:BaseUrl` in `DigiTask.Api/appsettings.json` controls task and password-reset links sent by email; its default is the production frontend URL. Override it with `ClientApp__BaseUrl` only when using a different frontend host.
