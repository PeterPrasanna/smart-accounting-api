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