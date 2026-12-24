using System.Security.Cryptography;
using System.Text;

namespace TR.Export.Db.Services;

/// <summary>A GUID derived from a string: the same string always gives the same GUID.</summary>
internal static class DeterministicGuid
{
    /// <summary>
    /// The MD5 hash (16 bytes) of the UTF-8 encoded value, used as the GUID's bytes.
    /// MD5 serves as an id function here, not for security.
    /// </summary>
    public static Guid Create(string value) => new(MD5.HashData(Encoding.UTF8.GetBytes(value)));
}
