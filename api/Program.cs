using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using ProjectTracker.Api.Common;
using ProjectTracker.Api.Data;
using ProjectTracker.Api.Services;

const string WebCorsPolicy = "web-client";

var builder = WebApplication.CreateBuilder(args);

// --- Configuration -----------------------------------------------------------
// Connection strings are never committed. appsettings.Development.json points at a
// local SQLite file (a path, not a secret); every other environment supplies
// ConnectionStrings__Default via the environment or user-secrets.
var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'Default' is not configured. Set the ConnectionStrings__Default " +
        "environment variable, or run: dotnet user-secrets set \"ConnectionStrings:Default\" \"...\" -p api");
}

// --- Services ----------------------------------------------------------------
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddControllers();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    // Model-binding failures must use the same envelope as our own validation
    // rather than ASP.NET's default ProblemDetails.
    options.InvalidModelStateResponseFactory = context =>
        new BadRequestObjectResult(ModelStateErrors.ToResponse(context.ModelState));
});

builder.Services.AddCors(options => options.AddPolicy(WebCorsPolicy, policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<UnhandledExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Client Project Tracker API", Version = "v1" });

    var xmlDocs = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xmlDocs))
    {
        options.IncludeXmlComments(xmlDocs);
    }
});

var app = builder.Build();

// --- Pipeline ----------------------------------------------------------------
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Convenience for local runs only. Other environments apply migrations as a
    // deliberate deployment step, not as a side effect of the app starting.
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DatabaseSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>());
}

app.UseCors(WebCorsPolicy);
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).ExcludeFromDescription();

app.Run();

/// <summary>Exposed so the integration tests can boot the real application.</summary>
public partial class Program;
