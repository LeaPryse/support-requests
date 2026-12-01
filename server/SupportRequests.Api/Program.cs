using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.OpenApi.Models;
using SupportRequests.Api.Data;
using SupportRequests.Api.Infrastructure;
using SupportRequests.Api.Services;
using SupportRequests.Api.Services.NaturalLanguage;

const string DevCorsPolicy = "DevClient";

var builder = WebApplication.CreateBuilder(args);

// Controllers + JSON: camelCase, enums as their string names only (no integers).
// DateOnly is serialized natively as "yyyy-MM-dd"; UTC DateTime values end with "Z".
builder.Services
    .AddControllers(options =>
    {
        // Query-string enums: defined names only (case-insensitive); "1", "99", "Foo" -> 400.
        options.ModelBinderProviders.Insert(0, new StrictEnumModelBinderProvider());
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.MapType<DateOnly>(() => new OpenApiSchema { Type = "string", Format = "date" });
});

// RFC 7807 ProblemDetails for all error responses.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// SQLite database (file path from ConnectionStrings:Default).
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ILookupService, LookupService>();

// Search results: SupportRequestService wrapped by a short TTL cache (Caching:SearchTtlSeconds, 0 disables).
// The cache instance is private to this decorator and size-bounded.
var searchCache = new MemoryCache(new MemoryCacheOptions { SizeLimit = 1000 });
var searchTtl = TimeSpan.FromSeconds(Math.Max(0, builder.Configuration.GetValue("Caching:SearchTtlSeconds", 60)));
builder.Services.AddScoped<SupportRequestService>();
builder.Services.AddScoped<ISupportRequestService>(sp =>
    new CachedSupportRequestService(sp.GetRequiredService<SupportRequestService>(), searchCache, searchTtl));
builder.Services.AddScoped<ISavedQueryService, SavedQueryService>();
builder.Services.AddScoped<INaturalSearchService, NaturalSearchService>();

// Free-text parser chosen by NaturalLanguage:Provider ("Keyword" | "Llm"; Llm needs ANTHROPIC_API_KEY, else keyword + warning); unknown values fail fast here.
builder.Services.AddNaturalLanguageParser(builder.Configuration);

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

app.UseExceptionHandler();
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
