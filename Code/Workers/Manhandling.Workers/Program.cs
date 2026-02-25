using Manhandling.Workers;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();

// Data
builder.AddNpgsqlDataSource("manhandlingdb");

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
