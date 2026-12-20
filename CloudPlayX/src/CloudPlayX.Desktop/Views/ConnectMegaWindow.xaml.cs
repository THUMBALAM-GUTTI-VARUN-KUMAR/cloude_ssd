using System.Windows;
using CloudPlayX.App;
using CloudPlayX.Diagnostics;
using CloudPlayX.Mount;

namespace CloudPlayX.Desktop.Views;

public partial class ConnectMegaWindow : Window
{
    private readonly AppHost _host;
    private CancellationTokenSource? _cts;
    private bool _busy;

    public ConnectMegaWindow(AppHost host)
    {
        _host = host;
        InitializeComponent();
        NameBox.Text = NextName();
    }

    public string RemoteName { get; private set; } = "";
    public bool ReadOnlyMount { get; private set; }

    private string NextName()
    {
        var name = "mega";
        for (int i = 2; _host.Remotes.Any(r => r.Name == name); i++) name = "mega" + i;
        return name;
    }

    private async void Connect(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        if (_host.Rclone is null)
        {
            ShowError("rclone was not found; see Diagnostics.");
            return;
        }
        _busy = true;
        _cts = new CancellationTokenSource();
        Status.Foreground = (System.Windows.Media.Brush)FindResource("Accent");
        ConnectButton.IsEnabled = false;
        Progress.Visibility = Visibility.Visible;
        var remote = string.IsNullOrWhiteSpace(NameBox.Text) ? NextName() : NameBox.Text.Trim();
        var req = new MegaConnector.Request(remote, EmailBox.Text.Trim(), PasswordBox.Password, TwoFactorBox.Text.Trim());
        var progress = new Progress<string>(m => Status.Text = m);
        try
        {
            await _host.Mega.ConnectAsync(_host.Rclone, req, progress, _cts.Token);
            if (_host.Settings.EncryptRcloneConfig)
            {
                Status.Text = "Encrypting the saved login (Windows DPAPI)…";
                await _host.RcloneConfig.EnsureEncryptedAsync(_host.Rclone, _host.CpxPath, _cts.Token);
            }
            RemoteName = remote;
            ReadOnlyMount = ReadOnlyBox.IsChecked == true;
            PasswordBox.Clear();
            DialogResult = true;
        }
        catch (OperationCanceledException)
        {
            Status.Text = "Cancelled.";
        }
        catch (Exception ex)
        {
            ShowError(Redactor.Redact(ex.Message));
        }
        finally
        {
            _busy = false;
            ConnectButton.IsEnabled = true;
            Progress.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowError(string text)
    {
        Status.Foreground = (System.Windows.Media.Brush)FindResource("Danger");
        Status.Text = text;
    }

    private void Cancel(object sender, RoutedEventArgs e)
    {
        if (_busy && _cts is { IsCancellationRequested: false }) _cts.Cancel();
        else DialogResult = false;
    }
}
