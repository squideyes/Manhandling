var builder = DistributedApplication.CreateBuilder(args);

// PostgreSQL — ephemeral (no persistent volume)
var postgres = builder.AddPostgres("postgres")
    .WithPgAdmin();

var manhandlingDb = postgres.AddDatabase("manhandlingdb");

// Services — all wired to the database
var api = builder.AddProject<Projects.Manhandling_Api>("manhandling-api")
    .WithReference(manhandlingDb)
    .WaitFor(manhandlingDb);

var web = builder.AddProject<Projects.Manhandling_Web>("manhandling-web")
    .WithReference(api)
    .WithReference(manhandlingDb)
    .WaitFor(manhandlingDb);

var workers = builder.AddProject<Projects.Manhandling_Workers>("manhandling-workers")
    .WithReference(manhandlingDb)
    .WaitFor(manhandlingDb);

builder.Build().Run();
