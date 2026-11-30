using System.Reflection;

namespace McpSqlServer.Tests;

// Project rule 3: Core knows nothing about the outside world, so it can be tested everywhere.
public class ArchitectureTests
{
    [Theory]
    [InlineData("McpSqlServer.Host")]
    [InlineData("McpSqlServer.Infrastructure")]
    [InlineData("Microsoft.Data.SqlClient")]
    [InlineData("System.Security.Cryptography.ProtectedData")]
    public void CoreDoesNotReference(string forbiddenAssembly)
    {
        var core = Assembly.Load(new AssemblyName("McpSqlServer.Core"));

        var references = core.GetReferencedAssemblies().Select(reference => reference.Name);

        Assert.DoesNotContain(forbiddenAssembly, references);
    }
}