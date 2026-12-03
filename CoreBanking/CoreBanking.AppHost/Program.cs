var builder = DistributedApplication.CreateBuilder(args);

// Khởi tạo PostgreSQL
var postgres = builder.AddPostgres("postgres")
                .WithImageTag("17")
                .WithVolume("corebanking-postgres-data", "/var/lib/postgresql/data")
                // .WithLifetime(ContainerLifetime.Transient)
                .WithPgAdmin(rbuilder =>
                {
                    rbuilder.WithImageTag("6.22.0");
                    // .WithVolume("corebanking-pgadmin-data", "/var/lib/pgadmin")
                });

// Tạo database
var coreBakingDb = postgres.AddDatabase("corebanking-db", "corebanking");

var migrationService = builder.AddProject<Projects.CoreBanking_MigrationService>(
    "corebanking-migrationservice")
    .WithReference(coreBakingDb);
    // .WaitFor(coreBakingDb);

var api = builder.AddProject<Projects.CoreBanking_API>(
    "corebanking-api"
).WithReference(coreBakingDb);
// .WaitFor(coreBakingDb)
// .WaitForCompletion(migrationService);

builder.Build().Run();
