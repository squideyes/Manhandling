using Manhandling.Migrations;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Data
builder.AddNpgsqlDataSource("manhandlingdb");

// Add services to the container.

var app = builder.Build();

// Apply migrations and seed test data (ephemeral DB — runs every startup)
await DatabaseInitializer.InitializeAsync(app.Services);

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.

app.UseHttpsRedirection();

app.Run();
