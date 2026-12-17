using System.Security.Cryptography;

namespace LusakaBusTerminus.Domain.ValueObjects;

/// <summary>Generates short human-friendly references like LUS-20251204-K7M2QX (no 0/O/1/I to avoid misreads).</summary>
internal static class ReferenceGenerator
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string Generate(string prefix, DateTime utcNow)
    {
        var chars = RandomNumberGenerator.GetItems<char>(Alphabet, 6);
        return $"{prefix}-{utcNow:yyyyMMdd}-{new string(chars)}";
    }
}
