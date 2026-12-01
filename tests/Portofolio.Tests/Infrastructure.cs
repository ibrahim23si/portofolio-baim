using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Portofolio.Data;
using Testcontainers.PostgreSql;

namespace Portofolio.Tests;

/// <summary>Satu container Postgres untuk seluruh test run (butuh Docker berjalan).</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    /// <summary>Connection string ke database baru yang unik (dibuat otomatis oleh migrasi).</summary>
    public string NewDatabase()
    {
        var b = new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = "test_" + Guid.NewGuid().ToString("N"),
        };
        return b.ConnectionString;
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}

/// <summary>Aplikasi lengkap di memori, terhubung ke database test sendiri.</summary>
public sealed class PortfolioFactory(string connectionString, bool adminConfigured = true) : WebApplicationFactory<Program>
{
    public const string SiteUrl = "https://baim.test";
    public const string AdminUsername = "baim";
    public const string AdminPassword = "rahasia-uji-123456";
    private static readonly string AdminHash = Portofolio.Auth.AdminCredentials.Hash(AdminPassword);

    public string ConnectionString { get; } = connectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Site:Url", SiteUrl);
        if (adminConfigured)
        {
            builder.UseSetting("Admin:Username", AdminUsername);
            builder.UseSetting("Admin:PasswordHash", AdminHash);
        }
    }

    /// <summary>Client yang menyimpan cookie tapi tidak mengikuti redirect (agar redirect bisa diperiksa).</summary>
    public HttpClient CreateBrowser() =>
        CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    /// <summary>Jalankan aksi dengan DbContext baru (scope sendiri).</summary>
    public async Task<T> WithDbAsync<T>(Func<PortfolioDb, Task<T>> action)
    {
        await using var scope = Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<PortfolioDb>());
    }

    public Task WithDbAsync(Func<PortfolioDb, Task> action) =>
        WithDbAsync(async db => { await action(db); return true; });
}

/// <summary>Basis kelas test: satu aplikasi + database bersih per kelas test.</summary>
[Collection(PostgresCollection.Name)]
public abstract class AppTest(PostgresFixture pg) : IAsyncLifetime
{
    protected PortfolioFactory App { get; private set; } = null!;

    public Task InitializeAsync()
    {
        App = new PortfolioFactory(pg.NewDatabase());
        _ = App.Server; // memicu startup: migrasi + seed
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await App.DisposeAsync();
}
