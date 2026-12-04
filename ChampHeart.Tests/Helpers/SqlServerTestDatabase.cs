using ChampHeart.API.Data;
using ChampHeart.API.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ChampHeart.Tests.Helpers;

/// <summary>
/// Owns a temporary SQL Server database for integration tests.
/// NEVER point CHAMPHEART_TEST_SQLSERVER at a production server.
/// </summary>
public sealed class SqlServerTestDatabase : IAsyncDisposable
{
    private readonly string _connectionString;

    public int ResourceId { get; private set; }
    public string UserId { get; } = "concurrency-test-member";

    private SqlServerTestDatabase(string connectionString)
    {
        _connectionString = connectionString;
    }

    public static async Task<SqlServerTestDatabase> CreateAsync()
    {
        // Uses LocalDB on Windows unless a dedicated local test instance is specified.
        var serverConnectionString =
            Environment.GetEnvironmentVariable("CHAMPHEART_TEST_SQLSERVER")
            ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true;";

        var builder = new SqlConnectionStringBuilder(serverConnectionString);

        // Prevent accidental database creation/deletion against Azure SQL.
        if (builder.DataSource.Contains("database.windows.net", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Concurrency tests must use a disposable LOCAL SQL Server instance, not Azure SQL.");
        }

        // Ignore any Initial Catalog in the supplied test-server connection string.
        // Every test run receives its own uniquely named, disposable database.
        builder.InitialCatalog = $"ChampHeart_Concurrency_{Guid.NewGuid():N}";
        var database = new SqlServerTestDatabase(builder.ConnectionString);

        try
        {
            await using var context = database.CreateContext();

            // Applies the actual SQL Server migrations, not EnsureCreated().
            await context.Database.MigrateAsync();

            context.Users.Add(new ApplicationUser
            {
                Id = database.UserId,
                UserName = "concurrency-test-member",
                NormalizedUserName = "CONCURRENCY-TEST-MEMBER",
                Email = "concurrency@test.local",
                NormalizedEmail = "CONCURRENCY@TEST.LOCAL"
            });

            var resource = new Resource
            {
                Name = "Concurrency Test Room",
                Category = "General Consultation",
                Description = "Temporary resource used only for SQL Server tests",
                Capacity = 1,
                IsActive = true
            };

            context.Resources.Add(resource);
            await context.SaveChangesAsync();
            database.ResourceId = resource.Id;
            return database;
        }
        catch
        {
            try { await database.DisposeAsync(); }
            catch { /* Preserve the original setup error. */ }
            throw;
        }
    }

    /// <summary>Returns a NEW DbContext with its own SQL Server connection.</summary>
    public ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(_connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }

    public async ValueTask DisposeAsync()
    {
        // All contexts created by the test should be disposed before this call.
        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
    }
}
