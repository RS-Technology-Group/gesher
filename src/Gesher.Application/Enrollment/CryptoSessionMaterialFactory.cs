using System.Security.Cryptography;
using Gesher.Application.Ports;
using Gesher.Core.Enrollment;

namespace Gesher.Application.Enrollment;

public sealed class CryptoSessionMaterialFactory : ISessionMaterialFactory
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public SessionCode CreateSessionCode()
    {
        Span<char> buffer = stackalloc char[6];
        Fill(buffer);
        return new SessionCode(new string(buffer));
    }

    public TemporaryAdapterName CreateTemporaryAdapterName()
    {
        Span<char> buffer = stackalloc char[4];
        Fill(buffer);
        return new TemporaryAdapterName($"Gesher-{new string(buffer)}");
    }

    private static void Fill(Span<char> buffer)
    {
        for (int index = 0; index < buffer.Length; index++)
        {
            buffer[index] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }
    }
}
