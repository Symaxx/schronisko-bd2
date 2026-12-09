using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Schronisko.App.Widoki;
using Schronisko.Core.Abstrakcje;
using Schronisko.Core.Bezpieczenstwo;
using Schronisko.Core.Serwisy;
using Schronisko.Data;

namespace Schronisko.App;

/// <summary>Composition root – jedyne miejsce, które zna wszystkie warstwy naraz.</summary>
internal static class Kompozycja
{
    public static ServiceProvider Zbuduj()
    {
        // Kolejność: appsettings.json < appsettings.local.json (poza repozytorium) < zmienna środowiskowa
        // SCHRONISKO_ConnectionStrings__Schronisko.
        var konfiguracja = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.local.json", optional: true)
            .AddEnvironmentVariables("SCHRONISKO_")
            .Build();

        var connectionString = konfiguracja.GetConnectionString("Schronisko")
            ?? throw new InvalidOperationException("Brak ConnectionStrings:Schronisko w konfiguracji.");

        var uslugi = new ServiceCollection();

        // Infrastruktura
        uslugi.AddSingleton<IPolaczenieFactory>(new SqlPolaczenieFactory(connectionString));
        uslugi.AddSingleton<IZegar, SystemowyZegar>();
        uslugi.AddSingleton<IHaszerKodu, Sha256HaszerKodu>();
        uslugi.AddSingleton<ISesja, Sesja>();

        // Repozytoria
        uslugi.AddSingleton<IOsobaRepozytorium, OsobaRepozytorium>();
        uslugi.AddSingleton<IZwierzeRepozytorium, ZwierzeRepozytorium>();
        uslugi.AddSingleton<IWizytaRepozytorium, WizytaRepozytorium>();
        uslugi.AddSingleton<IZadanieRepozytorium, ZadanieRepozytorium>();
        uslugi.AddSingleton<IZasobRepozytorium, ZasobRepozytorium>();

        // Serwisy (logika biznesowa)
        uslugi.AddSingleton<UwierzytelnianieSerwis>();
        uslugi.AddSingleton<ZwierzeSerwis>();
        uslugi.AddSingleton<WizytaSerwis>();
        uslugi.AddSingleton<ZadanieSerwis>();
        uslugi.AddSingleton<ZasobSerwis>();
        uslugi.AddSingleton<OsobySerwis>();

        // UI
        uslugi.AddTransient<LoginForm>();
        uslugi.AddTransient<MainForm>();
        uslugi.AddTransient<ZwierzetaView>();
        uslugi.AddTransient<WizytyView>();
        uslugi.AddTransient<ZadaniaView>();
        uslugi.AddTransient<ZasobyView>();
        uslugi.AddTransient<OsobyView>();

        return uslugi.BuildServiceProvider();
    }
}
