using McpSqlServer.Core.Connections;
using McpSqlServer.Infrastructure.Connections;

using Microsoft.Data.SqlClient;

namespace McpSqlServer.Tests.Connections;

public class SqlConnectionStringFactoryTests
{
    private static readonly ConnectionDefinition Remote =
        new("remote", "sqltest01", "Db", "app", ConnectionProfile.ReadOnly);

    [Theory]
    [InlineData("127.0.0.1,1436")]
    [InlineData("localhost")]
    [InlineData("LOCALHOST\\SQLEXPRESS")]
    [InlineData("tcp:127.0.0.1,1436")]
    public void IsLocal_AcceptsThisMachine(string server) => Assert.True(SqlConnectionStringFactory.IsLocal(server));

    [Theory]
    [InlineData("sqltest01")]
    [InlineData("localhost.example.com")]
    [InlineData("127.0.0.10")]
    [InlineData("10.0.0.5,1433")]
    public void IsLocal_RejectsOtherServers(string server) => Assert.False(SqlConnectionStringFactory.IsLocal(server));

    [Fact]
    public void Create_AlwaysEncryptsAndTrustsTheCertificateOnlyLocally()
    {
        var remote = new SqlConnectionStringBuilder(SqlConnectionStringFactory.Create(Remote, "p"));
        var local = new SqlConnectionStringBuilder(SqlConnectionStringFactory.Create(Remote with { Server = "127.0.0.1,1436" }, "p"));

        Assert.Equal(SqlConnectionEncryptOption.Mandatory, remote.Encrypt);
        Assert.False(remote.TrustServerCertificate);
        Assert.Equal(SqlConnectionEncryptOption.Mandatory, local.Encrypt);
        Assert.True(local.TrustServerCertificate);
    }

    [Fact]
    public void Create_UsesTheDefinitionValues()
    {
        var builder = new SqlConnectionStringBuilder(SqlConnectionStringFactory.Create(Remote, "p@ss;word"));

        Assert.Equal("sqltest01", builder.DataSource);
        Assert.Equal("Db", builder.InitialCatalog);
        Assert.Equal("app", builder.UserID);
        Assert.Equal("p@ss;word", builder.Password);
    }
}