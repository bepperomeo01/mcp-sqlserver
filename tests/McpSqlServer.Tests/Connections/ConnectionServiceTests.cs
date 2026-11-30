using McpSqlServer.Core.Connections;

namespace McpSqlServer.Tests.Connections;

public class ConnectionServiceTests
{
    private const string Password = "S3cret-Value";
    private static readonly ConnectionDefinition Dev =
        new("dev", "127.0.0.1,1436", "mcpsqlserverDev", "mcp_sqlserver_app", ConnectionProfile.ReadOnly);

    private readonly InMemoryConnectionStore _store = new();
    private readonly FakeConnectionTester _tester = new(result: true);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Add_StoresThePasswordOnlyProtected()
    {
        await CreateService().AddAsync(Dev, Password, Token);

        var stored = Assert.Single(_store.Connections);
        Assert.Equal(Dev, stored.Definition);
        Assert.NotEqual(Password, stored.ProtectedPassword);
        Assert.Equal(Password, new FakePasswordProtector().Unprotect(stored.ProtectedPassword));
    }

    [Fact]
    public async Task Add_RejectsADuplicateNameIgnoringCase()
    {
        var service = CreateService();
        await service.AddAsync(Dev, Password, Token);

        await Assert.ThrowsAsync<ConnectionException>(() => service.AddAsync(Dev with { Name = "DEV" }, Password, Token));
    }

    [Theory]
    [InlineData("")]
    [InlineData("has space")]
    [InlineData("semi;colon")]
    [InlineData("quote\"")]
    [InlineData("../escape")]
    public async Task Add_RejectsUnsafeNames(string name)
    {
        await Assert.ThrowsAsync<ConnectionException>(() => CreateService().AddAsync(Dev with { Name = name }, Password, Token));
    }

    [Fact]
    public async Task Add_RejectsAnEmptyPassword()
    {
        await Assert.ThrowsAsync<ConnectionException>(() => CreateService().AddAsync(Dev, string.Empty, Token));
    }

    [Fact]
    public async Task Add_RejectsMissingServerDatabaseOrLogin()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ConnectionException>(() => service.AddAsync(Dev with { Server = " " }, Password, Token));
        await Assert.ThrowsAsync<ConnectionException>(() => service.AddAsync(Dev with { Database = "" }, Password, Token));
        await Assert.ThrowsAsync<ConnectionException>(() => service.AddAsync(Dev with { Login = "" }, Password, Token));
    }

    [Fact]
    public async Task AddFromDbSetup_UsesTheSetupValuesAndTheGivenProfile()
    {
        var setup = new DbSetupValues("127.0.0.1,1436", "mcpsqlserverDev", "mcp_sqlserver_app", Password);

        await CreateService(setup).AddFromDbSetupAsync("dev", ConnectionProfile.Full, Token);

        var stored = Assert.Single(_store.Connections);
        Assert.Equal(new ConnectionDefinition("dev", setup.Server, setup.Database, setup.Login, ConnectionProfile.Full), stored.Definition);
        Assert.Equal(Password, new FakePasswordProtector().Unprotect(stored.ProtectedPassword));
    }

    [Fact]
    public async Task AddFromDbSetup_FailsWhenTheDatabaseIsNotSetUp()
    {
        await Assert.ThrowsAsync<ConnectionException>(() => CreateService(setup: null).AddFromDbSetupAsync("dev", ConnectionProfile.ReadOnly, Token));
    }

    [Fact]
    public async Task Edit_WithoutPasswordKeepsTheStoredOne()
    {
        var service = CreateService();
        await service.AddAsync(Dev, Password, Token);
        var before = _store.Connections[0].ProtectedPassword;

        await service.EditAsync("dev", new ConnectionChanges(Profile: ConnectionProfile.Full), password: "", Token);

        var stored = Assert.Single(_store.Connections);
        Assert.Equal(ConnectionProfile.Full, stored.Definition.Profile);
        Assert.Equal(Dev.Server, stored.Definition.Server);
        Assert.Equal(before, stored.ProtectedPassword);
    }

    [Fact]
    public async Task Edit_WithPasswordReplacesIt()
    {
        var service = CreateService();
        await service.AddAsync(Dev, Password, Token);

        await service.EditAsync("dev", new ConnectionChanges(), "New-Value-1", Token);

        Assert.Equal("New-Value-1", new FakePasswordProtector().Unprotect(Assert.Single(_store.Connections).ProtectedPassword));
    }

    [Fact]
    public async Task Edit_FailsForAnUnknownConnection()
    {
        await Assert.ThrowsAsync<ConnectionException>(() => CreateService().EditAsync("missing", new ConnectionChanges(), null, Token));
    }

    [Fact]
    public async Task List_ReturnsDefinitionsSortedByName()
    {
        var service = CreateService();
        await service.AddAsync(Dev with { Name = "zeta" }, Password, Token);
        await service.AddAsync(Dev with { Name = "alpha" }, Password, Token);

        var names = (await service.ListAsync(Token)).Select(c => c.Name);

        Assert.Equal(["alpha", "zeta"], names);
    }

    [Fact]
    public async Task Test_PassesTheUnprotectedPasswordToTheTester()
    {
        var service = CreateService();
        await service.AddAsync(Dev, Password, Token);

        Assert.True(await service.TestAsync("dev", Token));
        Assert.Equal(Password, _tester.LastPassword);
    }

    [Fact]
    public async Task Remove_DeletesOnlyThatConnection()
    {
        var service = CreateService();
        await service.AddAsync(Dev, Password, Token);
        await service.AddAsync(Dev with { Name = "other" }, Password, Token);

        await service.RemoveAsync("dev", Token);

        Assert.Equal("other", Assert.Single(_store.Connections).Definition.Name);
    }

    [Fact]
    public async Task ErrorMessages_NeverContainServerLoginOrPassword()
    {
        var service = CreateService();
        await service.AddAsync(Dev, Password, Token);

        var errors = new List<ConnectionException>
        {
            await Assert.ThrowsAsync<ConnectionException>(() => service.AddAsync(Dev, Password, Token)),
            await Assert.ThrowsAsync<ConnectionException>(() => service.AddAsync(Dev with { Name = "x", Login = "" }, Password, Token)),
            await Assert.ThrowsAsync<ConnectionException>(() => service.TestAsync("missing", Token)),
        };

        foreach (var error in errors)
        {
            Assert.DoesNotContain(Dev.Server, error.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(Dev.Login, error.Message, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(Password, error.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void DbSetupValues_ToStringHidesThePassword()
    {
        var values = new DbSetupValues("127.0.0.1,1436", "db", "login", Password);

        Assert.DoesNotContain(Password, values.ToString(), StringComparison.Ordinal);
    }

    private ConnectionService CreateService(DbSetupValues? setup = null) =>
        new(_store, new FakePasswordProtector(), _tester, new FakeDbSetupSource(setup));
}