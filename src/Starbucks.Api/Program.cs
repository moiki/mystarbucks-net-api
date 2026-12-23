using Scalar.AspNetCore;
using Serilog;
using Serilog.Sinks.SystemConsole.Themes;
using Starbucks.Api.Infrastructure;
using Starbucks.Api.Options;
using Starbucks.Application;
using Starbucks.Persistence;

var builder = WebApplication.CreateBuilder(args);

Console.WriteLine($"Env: {builder.Environment.EnvironmentName}");
Console.WriteLine($"ContentRoot: {builder.Environment.ContentRootPath}");

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console(
        theme: AnsiConsoleTheme.Code,
        outputTemplate:
            "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext,-28} {Message:lj}{NewLine}{Exception}"));

builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddCorsPolicy(builder.Configuration);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Applies pending migrations and then invokes the idempotent seed.
    await app.Services.InitializePersistenceAsync();
}

// Emits one structured summary line per HTTP request instead of the noisy
// "Request starting/finished" pair from the default hosting diagnostics.
app.UseSerilogRequestLogging();
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseCors(CorsOptions.PolicyName);
app.UseAuthorization();

app.MapControllers();

app.Run();
