var builder = DistributedApplication.CreateBuilder(args);

// Khởi tạo PostgreSQL
var postgres = builder.AddPostgres("postgres")
                .WithImageTag("17")
                .WithVolume("corebanking-postgres-data", "/var/lib/postgresql/data")
                .WithLifetime(ContainerLifetime.Persistent)
                .WithPgAdmin(rbuilder =>
                {
                    rbuilder.WithImageTag("6.22.0");
                    // .WithVolume("corebanking-pgadmin-data", "/var/lib/pgadmin")
                });

// Tạo database
var coreBankingDb = postgres.AddDatabase("corebanking-db", "corebanking");

// var migrationService = builder.AddProject<Projects.CoreBanking_MigrationService>(
//     "corebanking-migrationservice")
//     .WithReference(coreBakingDb)
//     .WaitFor(coreBakingDb);

// Migration Service
var migrationService = builder.AddDotnetProject(
        "corebanking-migrationservice",
        @"..\..\CoreBanking.MigrationService\CoreBanking.MigrationService.csproj")
    .WithReference(coreBankingDb)
    .WaitFor(coreBankingDb);

// var api = builder.AddProject<Projects.CoreBanking_API>(
//     "corebanking-api"
// ).WithReference(coreBankingDb)
// .WaitFor(coreBankingDb)
// .WaitForCompletion(migrationService);

// API
var api = builder.AddDotnetProject(
        "corebanking-api",
        @"..\..\CoreBanking.API\CoreBanking.API.csproj")
    .WithReference(coreBankingDb)
    .WaitFor(coreBankingDb)
    .WaitForCompletion(migrationService);

builder.Build().Run();
