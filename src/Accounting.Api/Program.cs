
using Accounting.Api.Middleware;
using Accounting.Application;
using Accounting.Infrastructure;
using Accounting.Infrastructure.Persistence;
using Accounting.Infrastructure.Persistence.Seed;
using System.Text.Json.Serialization;
using Accounting.Infrastructure.Identity;
using Microsoft.OpenApi;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsEnvironment("Testing"))
{
    // Test configuration is supplied by
    // AccountingApiFactory.
}

// Application layer.
builder.Services.AddApplication();

// Infrastructure layer.
builder.Services.AddInfrastructure(builder.Configuration);

// Controllers.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(
                allowIntegerValues: false));
    });

// Global exception handling.
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddProblemDetails();

// Swagger.
builder.Services.AddEndpointsApiExplorer();


builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Smart Accounting API",
        Version = "v1",
        Description = "Accounting and invoice management API " +
                      "with JWT authentication and role-based authorization."
    });

    options.AddSecurityDefinition("Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter your JWT access token."
        });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(
                "Bearer", document)] = new List<string>()
        });
});


// Health checks.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AccountingDbContext>("sqlserver");

var app = builder.Build();

// Global exception middleware.
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "Smart Accounting API v1");
    });

    await using var scope =
        app.Services.CreateAsyncScope();

    var services = scope.ServiceProvider;

    if (app.Configuration.GetValue<bool>(
        "Database:ApplyMigrations"))
    {
        var context = services
            .GetRequiredService<AccountingDbContext>();

        app.Logger.LogInformation(
            "Applying database migrations.");

        await context.Database.MigrateAsync();
    }

    if (app.Configuration.GetValue<bool>(
        "Database:SeedDemoData"))
    {
        var databaseSeeder = services
            .GetRequiredService<DatabaseSeeder>();

        await databaseSeeder.SeedAsync();
    }

    if (app.Configuration.GetValue<bool>(
        "Database:SeedIdentity"))
    {
        var identitySeeder = services
            .GetRequiredService<IdentitySeeder>();

        await identitySeeder.SeedAsync();
    }
}


app.MapControllers();

app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
