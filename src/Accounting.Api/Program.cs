
using Accounting.Infrastructure;
using Accounting.Infrastructure.Persistence;
using Accounting.Infrastructure.Persistence.Seed;

var builder = WebApplication.CreateBuilder(args);

// Infrastructure.
builder.Services.AddInfrastructure(builder.Configuration);

// Controllers.
builder.Services.AddControllers();

// Swagger.
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Smart Accounting API",
        Version = "v1",
        Description = "Accounting and invoice management API."
    });
});

// Health checks.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AccountingDbContext>("sqlserver");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "Smart Accounting API V1");
    });

    // Seed demo data only in development.
    if (app.Configuration.GetValue<bool>("Database:SeedDemoData"))
    {
        await using var scope = app.Services.CreateAsyncScope();

        var seeder = scope.ServiceProvider
            .GetRequiredService<DatabaseSeeder>();

        await seeder.SeedAsync();
    }
}

app.MapControllers();

app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
