# Troubleshooting

## NU1107 — Microsoft.OpenApi dependency conflict

### Problem

Running `dotnet restore` fails with error NU1107 due to incompatible transitive dependencies between Swashbuckle.AspNetCore 11.0.1 and Microsoft.AspNetCore.OpenApi 10.0.15.

### Root cause

The default .NET 10 Web API template includes Microsoft.AspNetCore.OpenApi, which requires a different major version of Microsoft.OpenApi than Swashbuckle.

### Solution

Remove the redundant OpenAPI package:

```powershell
dotnet remove src/Accounting.Api package Microsoft.AspNetCore.OpenApi
dotnet restore
dotnet build
```

### Technical decision

Use Swashbuckle as the single OpenAPI documentation provider to avoid incompatible dependencies and provide Swagger UI.

### Lesson learned

Review transitive dependencies when introducing new NuGet packages, especially when they overlap with built-in framework features.

## SQL Server — TCP connection timeout (Error 258)

### Problem

Running `dotnet ef database update` failed with a SQL Server TCP connection timeout, although the Docker container was healthy.

### Diagnosis

- SQL Server was running inside Docker.
- The application compiled successfully.
- SQL Server accepted connections from inside the container.
- The connection between the Windows host and SQL Server required further investigation.

### Solution

Use an explicit TCP IPv4 address in the connection string:

```text
Server=tcp:127.0.0.1,1433;Database=SmartAccounting;User Id=sa;Password=<LOCAL_PASSWORD>;Encrypt=True;TrustServerCertificate=True;Connect Timeout=15;
```

Store the connection string using .NET User Secrets.

Verify the effective Entity Framework configuration using `dotnet ef dbcontext info`, then run the database migration again.

### Result

The initial migration `20261126141621_InitialCreate` was successfully applied using Entity Framework Core 10.0.15.

All four business tables, foreign keys and eight indexes were created.

### Lesson learned

A healthy Docker container does not necessarily guarantee connectivity from the host application. Verify port mappings, network connectivity and effective application configuration independently.

The explicit IPv4 connection configuration resolved the observed issue, although the exact underlying network cause was not conclusively established.