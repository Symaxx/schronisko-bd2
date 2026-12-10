namespace Schronisko.Core.Domena;

/// <summary>Bazowy wyjątek "oczekiwany" – jego komunikat można pokazać użytkownikowi.</summary>
public abstract class SchroniskoException : Exception
{
    protected SchroniskoException(string komunikat, Exception? inner = null) : base(komunikat, inner) { }
}

public sealed class WalidacjaException : SchroniskoException
{
    public IReadOnlyList<string> Bledy { get; }

    public WalidacjaException(IEnumerable<string> bledy) : this(bledy.ToList()) { }

    public WalidacjaException(string blad) : this(new List<string> { blad }) { }

    private WalidacjaException(List<string> bledy) : base(string.Join(Environment.NewLine, bledy)) =>
        Bledy = bledy;
}

public sealed class BrakUprawnienException(string komunikat, Exception? inner = null)
    : SchroniskoException(komunikat, inner);

public sealed class NieudaneLogowanieException(string komunikat) : SchroniskoException(komunikat);

public sealed class NieZnalezionoException(string komunikat, Exception? inner = null)
    : SchroniskoException(komunikat, inner);

public sealed class KonfliktDanychException(string komunikat, Exception? inner = null)
    : SchroniskoException(komunikat, inner);

public sealed class BladBazyDanychException(string komunikat, Exception? inner = null)
    : SchroniskoException(komunikat, inner);
