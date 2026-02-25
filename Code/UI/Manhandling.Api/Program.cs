using Manhandling.Data;
using Manhandling.Migrations;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Data — tell EF Core that migrations live in the Migrations project, not the Data project
builder.AddNpgsqlDbContext<ManhandlingDbContext>("manhandlingdb",
    configureDbContextOptions: options =>
    {
        options.UseNpgsql(npgsql => npgsql.MigrationsAssembly("Manhandling.Migrations"));
    });

// Add services to the container.

var app = builder.Build();

// Apply migrations and seed test data (ephemeral DB — runs every startup)
await DatabaseInitializer.InitializeAsync(app.Services);

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.

app.UseHttpsRedirection();

app.Run();
