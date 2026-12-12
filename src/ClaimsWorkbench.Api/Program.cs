using System.Text.Json.Serialization;
using ClaimsWorkbench.Api.Infrastructure;
using ClaimsWorkbench.Core.Data;
using ClaimsWorkbench.Core.Services;

var builder = WebApplication.CreateBuilder(args);

// Controllers, with enums sent as text ("UnderReview") instead of numbers.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Central error handling -> consistent 400 / 404 / 409 / 500 responses.
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

// Allow the frontend dev servers (Angular = 4200, React/Vite = 5173) to call this API.
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
    .WithOrigins("http://localhost:4200", "http://localhost:5173")
    .AllowAnyHeader()
    .AllowAnyMethod()));

// Composition root: wire the Core classes together.
var dbPath = builder.Configuration["Database:Path"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "claims-db.json");
Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

builder.Services.AddSingleton<IClaimRepository>(new JsonClaimRepository(dbPath));
builder.Services.AddSingleton<IRepairerNotifier>(new FakeRepairerNotifier(failureRate: 0.25));
builder.Services.AddSingleton(sp => new ClaimService(
    sp.GetRequiredService<IClaimRepository>(),
    sp.GetRequiredService<IRepairerNotifier>()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Frontend");
app.MapControllers();

app.Run();
public partial class Program { }