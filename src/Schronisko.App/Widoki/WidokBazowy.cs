namespace Schronisko.App.Widoki;

/// <summary>Zakładka głównego okna. OdswiezAsync wczytuje dane z serwisów.</summary>
internal abstract class WidokBazowy : UserControl
{
    public abstract Task OdswiezAsync();
}
