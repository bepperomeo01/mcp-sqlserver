using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;

using McpSqlServer.Core.Connections;

namespace McpSqlServer.Infrastructure.Connections;

// DPAPI with the current Windows user: the protected password is useless on another machine, for another user or
// after a reinstall. Then the password is entered again from the password manager.
[SupportedOSPlatform("windows")]
public sealed class DpapiPasswordProtector : IPasswordProtector
{
    // Ties the protected value to this application: other DPAPI users of the same Windows account cannot reuse it.
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("McpSqlServer.Connections.v1");

    public string Protect(string password)
    {
        ArgumentNullException.ThrowIfNull(password);
        var data = ProtectedData.Protect(Encoding.UTF8.GetBytes(password), Entropy, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(data);
    }

    public string Unprotect(string protectedPassword)
    {
        ArgumentNullException.ThrowIfNull(protectedPassword);
        try
        {
            var data = ProtectedData.Unprotect(Convert.FromBase64String(protectedPassword), Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(data);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            throw new ConnectionException(
                "The stored password cannot be decrypted (another machine or Windows user?): set it again with connections edit.", ex);
        }
    }
}