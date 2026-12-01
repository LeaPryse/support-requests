using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SupportRequests.Api.Data;

const string DevCorsPolicy = "DevClient";

var builder = WebApplication.CreateBuilder(args);

// Controllers + JSON: camelCase, enums as their string names only (no integers).
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// RFC 7807 ProblemDetails for all error responses.
builder.Services.AddProblemDetails();

// TODO (phase 4): builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// SQLite database (file path from ConnectionStrings:Default).
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// TODO (phase 4): register services as Scoped (ISupportRequestService, ISavedQueryService, ...).

// TODO (phase 5): register INaturalLanguageQueryParser based on
//   builder.Configuration["NaturalLanguage:Provider"] ("Keyword").

builder.Services.AddCors(options =>
{
    options.AddPolicy(DevCorsPolicy, policy => policy
        .WithOrigins("http://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

// Create the schema (EnsureCreated - no migrations in this POC) and seed it (idempotent).
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DbSeeder.SeedAsync(db);
}

// TODO (phase 4): app.UseExceptionHandler(); once the IExceptionHandler is registered.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseCors(DevCorsPolicy);
}

app.MapControllers();

app.Run();

// Exposes Program to WebApplicationFactory<Program> in SupportRequests.Tests.
public partial class Program;
