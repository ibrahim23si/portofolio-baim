using Microsoft.Extensions.Configuration;
using Npgsql;
using Portofolio.Data;

namespace Portofolio.Tests;

public sealed class ConnectionStringTests
{
    [Fact]
    public void Neon_uri_is_converted_to_npgsql_format()
    {
        var cs = ConnectionString.FromUri(
            "postgresql://baim_owner:p%40ss%3Aword@ep-cool-name-123456.ap-southeast-1.aws.neon.tech/portofolio?sslmode=require&channel_binding=require");
        var b = new NpgsqlConnectionStringBuilder(cs);

        Assert.Equal("ep-cool-name-123456.ap-southeast-1.aws.neon.tech", b.Host);
        Assert.Equal(5432, b.Port);
        Assert.Equal("portofolio", b.Database);
        Assert.Equal("baim_owner", b.Username);
        Assert.Equal("p@ss:word", b.Password);
        Assert.Equal(SslMode.Require, b.SslMode);
        Assert.Equal(ChannelBinding.Require, b.ChannelBinding);
    }

    [Fact]
    public void Npgsql_format_is_kept_and_gss_is_disabled()
    {
        var b = new NpgsqlConnectionStringBuilder(ConnectionString.Resolve(
            Config("Host=localhost;Port=5433;Database=portofolio;Username=u;Password=p")));

        Assert.Equal("localhost", b.Host);
        Assert.Equal(5433, b.Port);
        Assert.Equal("portofolio", b.Database);
        Assert.Equal(GssEncryptionMode.Disable, b.GssEncryptionMode);
    }

    [Fact]
    public void Missing_connection_string_gives_clear_error()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => ConnectionString.Resolve(Config(null)));
        Assert.Contains("ConnectionStrings__Default", ex.Message);
    }

    private static IConfiguration Config(string? value) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = value })
            .Build();
}
