using System.Text.Json;
using System.Text.Json.Serialization;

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

// TODO (phase 3, database-sqlite): register AppDbContext with
//   builder.Configuration.GetConnectionString("Default") via UseSqlite(...).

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

// TODO (phase 3): ensure the database is created and run DbSeeder.SeedAsync at startup.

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
