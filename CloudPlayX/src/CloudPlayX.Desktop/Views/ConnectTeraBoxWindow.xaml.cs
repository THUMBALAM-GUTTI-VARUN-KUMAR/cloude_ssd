using System.Diagnostics;
using System.Windows;
using System.Windows.Media.Imaging;
using CloudPlayX.App;
using CloudPlayX.Diagnostics;
using CloudPlayX.TeraBox;
using Microsoft.Win32;

namespace CloudPlayX.Desktop.Views;

public partial class ConnectTeraBoxWindow : Window
{
    private readonly AppHost _host;
    private CancellationTokenSource? _cts;
    private bool _busy;

    public ConnectTeraBoxWindow(AppHost host)
    {
        _host = host;
        InitializeComponent();
        AccountNameBox.Text = NextName();
        Refresh();
    }

    public TeraBoxUser? User { get; private set; }
    public string RemoteName { get; private set; } = TeraBoxService.RemoteName;

    private string NextName()
    {
        var name = TeraBoxService.RemoteName;
        for (int i = 2; _host.Remotes.Any(r => r.Name.Equals(name, StringComparison.OrdinalIgnoreCase)); i++)
            name = TeraBoxService.RemoteName + i;
        return name;
    }

    private TeraBoxService TargetService()
    {
        var name = string.IsNullOrWhiteSpace(AccountNameBox.Text) ? TeraBoxService.RemoteName : AccountNameBox.Text.Trim();
        RemoteName = TeraBoxService.BaseRemoteName(name);
        return _host.GetTeraBoxService(RemoteName);
    }

    private void Refresh()
    {
        var client = _host.TeraBox.Client;
        NeedKeysBox.Visibility = client is null ? Visibility.Visible : Visibility.Collapsed;
        SignInBox.Visibility = client is null ? Visibility.Collapsed : Visibility.Visible;
        if (client != null) KeyInfo.Text = $"TeraBox app credentials loaded (files are kept in TeraBox under “{client.AppRoot}”).";
    }

    private void SignInWeb(object s, RoutedEventArgs e)
    {
        if (_busy) return;
        var svc = TargetService();
        var w = new TeraBoxWebSignInWindow(_host, svc) { Owner = this };
        if (w.ShowDialog() != true || w.User is null) return;
        User = w.User;
        DialogResult = true;
    }

    private void OpenDocs(object s, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("https://www.terabox.com/integrations/docs?lang=en") { UseShellExecute = true });

    private void LoadKeys(object s, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Title = "Choose terabox-client.json", Filter = "TeraBox app credentials (*.json)|*.json" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            _host.TeraBox.ImportClientFile(dlg.FileName);
            Status.Text = "Credentials saved (encrypted for your Windows account).";
            Refresh();
        }
        catch (Exception ex) when (ex is FormatException or System.Text.Json.JsonException or IOException or InvalidOperationException)
        {
            ShowError("That file is not valid TeraBox app credentials: " + ex.Message);
        }
    }

    private async void SignIn(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        _cts = new CancellationTokenSource();
        SignInButton.IsEnabled = false;
        Progress.Visibility = Visibility.Visible;
        Status.Foreground = (System.Windows.Media.Brush)FindResource("Accent");
        try
        {
            var svc = TargetService();
            Status.Text = "Asking TeraBox for a sign-in code…";
            var dev = await svc.StartLoginAsync(_cts.Token);
            var img = new BitmapImage();
            img.BeginInit();
            img.StreamSource = new MemoryStream(dev.QrPng);
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.EndInit();
            QrImage.Source = img;
            QrBox.Visibility = Visibility.Visible;
            Status.Text = $"Waiting for approval in the TeraBox app (code valid for {dev.ExpiresIn.TotalMinutes:0} minutes)…";
            User = await svc.FinishLoginAsync(dev, _cts.Token);
            _host.SaveSettings();
            DialogResult = true;
        }
        catch (OperationCanceledException) { Status.Text = "Cancelled."; }
        catch (Exception ex) { ShowError(Redactor.Redact(ex.Message)); }
        finally
        {
            _busy = false;
            SignInButton.IsEnabled = true;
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
