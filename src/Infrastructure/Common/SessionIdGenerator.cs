using System.Security.Cryptography;
using Application.Abstractions.Common;

namespace Infrastructure.Common;

public sealed class SessionIdGenerator : ISessionIdGenerator
{
    public string Generate()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}
