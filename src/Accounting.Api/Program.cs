
var builder = WebApplication.CreateBuilder(args);

// Register application services.
builder.Services.AddControllers();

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

builder.Services.AddHealthChecks();

var app = builder.Build();

// Enable API documentation in development.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "Smart Accounting API V1");
    });
}

app.MapControllers();

app.MapHealthChecks("/health");

app.Run();

// Required for future integration tests.
public partial class Program { }
