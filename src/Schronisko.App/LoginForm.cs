using Schronisko.Core.Domena;
using Schronisko.Core.Serwisy;

namespace Schronisko.App;

internal sealed class LoginForm : Form
{
    private readonly UwierzytelnianieSerwis _auth;
    private readonly TextBox _kod = new() { UseSystemPasswordChar = true };
    private readonly Label _blad = new() { ForeColor = Color.Firebrick, AutoSize = true, MaximumSize = new Size(320, 0) };
    private readonly Button _zaloguj = UiPomocnik.Przycisk("Zaloguj");

    public LoginForm(UwierzytelnianieSerwis auth)
    {
        _auth = auth;
        Text = "Schronisko – logowanie";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(LogicalToDeviceUnits(400), LogicalToDeviceUnits(210));

        var naglowek = new Label { Text = "Zeskanuj lub wpisz kod karty", AutoSize = true, Font = new Font(Font, FontStyle.Bold) };
        var uklad = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(16)
        };
        _kod.Width = LogicalToDeviceUnits(360);
        _zaloguj.Width = LogicalToDeviceUnits(360);
        _blad.MaximumSize = new Size(LogicalToDeviceUnits(360), 0);
        uklad.Controls.AddRange([naglowek, _kod, _zaloguj, _blad]);
        Controls.Add(uklad);

        AcceptButton = _zaloguj;
        _zaloguj.Click += async (_, _) => await ZalogujAsync();
    }

    private async Task ZalogujAsync()
    {
        _zaloguj.Enabled = false;
        _blad.Text = string.Empty;
        try
        {
            await _auth.ZalogujAsync(_kod.Text);
            DialogResult = DialogResult.OK;
        }
        catch (SchroniskoException ex)
        {
            _blad.Text = ex.Message;
            _kod.Clear();
            _kod.Focus();
        }
        catch (Exception ex)
        {
            _blad.Text = "Nieoczekiwany błąd: " + ex.Message;
        }
        finally
        {
            _zaloguj.Enabled = true;
        }
    }
}
