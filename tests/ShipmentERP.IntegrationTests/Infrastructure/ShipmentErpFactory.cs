using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;

namespace ShipmentERP.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the real API (Development: migrations + demo seed) against a dedicated, freshly created SQL Server database.
/// The connection string comes from <see cref="ConnectionVariable"/> (CI) or defaults to LocalDB.
/// </summary>
public sealed class ShipmentErpFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string ConnectionVariable = "SHIPMENTERP_TEST_CONNECTION";
    private const string ConnectionSetting = "ConnectionStrings:Default";
    private const string DevelopmentEnvironment = "Development";
    private const string MasterDatabase = "master";
    private const string DefaultConnection =
        "Server=(localdb)\\MSSQLLocalDB;Database=ShipmentERP_IntegrationTests;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";
    private const string DropDatabaseSql =
        "IF DB_ID(@name) IS NOT NULL BEGIN DECLARE @sql nvarchar(400) = N'ALTER DATABASE ' + QUOTENAME(@name) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ' + QUOTENAME(@name); EXEC (@sql); END";
    private const string NameParameter = "@name";

    public static string ConnectionString => Environment.GetEnvironmentVariable(ConnectionVariable) ?? DefaultConnection;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(DevelopmentEnvironment);
        builder.UseSetting(ConnectionSetting, ConnectionString);
    }

    public async Task InitializeAsync()
    {
        await DropDatabaseAsync();
        _ = Server;   // starts the host: migrations and seed run once for the whole test collection
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    private static async Task DropDatabaseAsync()
    {
        var target = new SqlConnectionStringBuilder(ConnectionString);
        var master = new SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = MasterDatabase };

        await using var connection = new SqlConnection(master.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(DropDatabaseSql, connection);
        command.Parameters.AddWithValue(NameParameter, target.InitialCatalog);
        await command.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ShipmentErpFactory>
{
    public const string Name = "ShipmentERP API";
}
