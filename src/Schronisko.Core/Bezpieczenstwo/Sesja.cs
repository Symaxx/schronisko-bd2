using Schronisko.Core.Domena;

namespace Schronisko.Core.Bezpieczenstwo;

public interface ISesja
{
    Uzytkownik? Biezacy { get; }
    bool Ma(Uprawnienie uprawnienie);

    /// <summary>Zwraca zalogowanego użytkownika albo rzuca <see cref="BrakUprawnienException"/>.</summary>
    Uzytkownik Wymagaj(Uprawnienie uprawnienie);

    void Zaloguj(Uzytkownik uzytkownik);
    void Wyloguj();
}

public sealed class Sesja : ISesja
{
    public Uzytkownik? Biezacy { get; private set; }

    public void Zaloguj(Uzytkownik uzytkownik) => Biezacy = uzytkownik ?? throw new ArgumentNullException(nameof(uzytkownik));

    public void Wyloguj() => Biezacy = null;

    public bool Ma(Uprawnienie uprawnienie) =>
        Biezacy is not null && PolitykaUprawnien.Ma(Biezacy.Rola, uprawnienie);

    public Uzytkownik Wymagaj(Uprawnienie uprawnienie)
    {
        if (Biezacy is null)
            throw new BrakUprawnienException("Użytkownik nie jest zalogowany.");
        if (!PolitykaUprawnien.Ma(Biezacy.Rola, uprawnienie))
            throw new BrakUprawnienException($"Rola „{Biezacy.Rola}” nie ma uprawnienia do tej operacji.");
        return Biezacy;
    }
}
