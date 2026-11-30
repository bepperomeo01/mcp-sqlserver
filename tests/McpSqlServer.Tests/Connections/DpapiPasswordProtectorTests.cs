using System.Runtime.Versioning;

using McpSqlServer.Core.Connections;
using McpSqlServer.Infrastructure.Connections;

namespace McpSqlServer.Tests.Connections;

// Windows only (coding rule 24): on Linux CI these tests are reported as skipped, not failed.
[SupportedOSPlatform("windows")]
public class DpapiPasswordProtectorTests
{
    public static bool IsWindows => OperatingSystem.IsWindows();

    [Fact(SkipUnless = nameof(IsWindows), Skip = "DPAPI exists only on Windows")]
    public void ProtectThenUnprotect_RoundTripsWithoutStoringThePlainValue()
    {
        var protector = new DpapiPasswordProtector();

        var protectedValue = protector.Protect("S3cret-Value");

        Assert.DoesNotContain("S3cret-Value", protectedValue, StringComparison.Ordinal);
        Assert.Equal("S3cret-Value", protector.Unprotect(protectedValue));
    }

    [Fact(SkipUnless = nameof(IsWindows), Skip = "DPAPI exists only on Windows")]
    public void Unprotect_ReportsAValueFromElsewhereClearly()
    {
        var protector = new DpapiPasswordProtector();

        Assert.Throws<ConnectionException>(() => protector.Unprotect(Convert.ToBase64String([1, 2, 3])));
    }
}