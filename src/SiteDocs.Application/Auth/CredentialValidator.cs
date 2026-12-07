using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace SiteDocs.Application.Auth;

/// <summary>
/// Checks one configured username/password pair.
/// Both sides are hashed to a fixed length first, then compared in constant time,
/// so response time does not leak how much of a guess was right.
/// </summary>
public sealed class CredentialValidator(IOptions<AuthOptions> options) : ICredentialValidator
{
    private readonly byte[] _user = Hash(options.Value.Username);
    private readonly byte[] _password = Hash(options.Value.Password);

    public bool IsValid(string username, string password)
    {
        // Non-short-circuit &: always compare both.
        return CryptographicOperations.FixedTimeEquals(Hash(username), _user)
             & CryptographicOperations.FixedTimeEquals(Hash(password), _password);
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
