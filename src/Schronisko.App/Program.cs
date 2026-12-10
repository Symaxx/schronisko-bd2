using Microsoft.Extensions.DependencyInjection;
using Schronisko.Core.Bezpieczenstwo;

namespace Schronisko.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => UiPomocnik.PokazBlad(null, e.Exception);

        try
        {
            using var uslugi = Kompozycja.Zbuduj();
            var sesja = uslugi.GetRequiredService<ISesja>();

            while (true)
            {
                using (var logowanie = uslugi.GetRequiredService<LoginForm>())
                {
                    if (logowanie.ShowDialog() != DialogResult.OK) break;
                }

                using var glowne = uslugi.GetRequiredService<MainForm>();
                glowne.ShowDialog();
                sesja.Wyloguj();
                if (!glowne.WylogowanoPrzyciskiem) break;
            }
        }
        catch (Exception ex)
        {
            UiPomocnik.PokazBlad(null, ex);
        }
    }
}
