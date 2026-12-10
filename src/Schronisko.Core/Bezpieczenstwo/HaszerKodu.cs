using System.Security.Cryptography;
using System.Text;

namespace Schronisko.Core.Bezpieczenstwo;

public interface IHaszerKodu
{
    string Zahaszuj(string kod);
}

/// <summary>
/// SHA-256 z kodu karty (UTF-8) zapisany jako HEX wielkimi literami – identycznie jak
/// CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', '...'), 2) w SQL Server.
/// </summary>
public sealed class Sha256HaszerKodu : IHaszerKodu
{
    public string Zahaszuj(string kod)
    {
        ArgumentNullException.ThrowIfNull(kod);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(kod.Trim())));
    }
}
