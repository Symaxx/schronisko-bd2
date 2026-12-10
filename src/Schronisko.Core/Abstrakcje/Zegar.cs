namespace Schronisko.Core.Abstrakcje;

/// <summary>Abstrakcja czasu – pozwala deterministycznie testować reguły zależne od daty.</summary>
public interface IZegar
{
    DateTime Teraz { get; }
    DateOnly Dzisiaj => DateOnly.FromDateTime(Teraz);
}

public sealed class SystemowyZegar : IZegar
{
    public DateTime Teraz => DateTime.Now;
}
