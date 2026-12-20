using System.Windows;
using System.Windows.Controls;
using CloudPlayX.App;
using CloudPlayX.Diagnostics;
using CloudPlayX.Mount;

namespace CloudPlayX.Desktop.Views;

public partial class ConnectMoreCloudsWindow : Window
{
    private readonly AppHost _host;
    private CancellationTokenSource? _cts;
    private bool _busy;

    public ConnectMoreCloudsWindow(AppHost host)
    {
        _host = host;
        InitializeComponent();
        UpdateUi();
    }

    public string RemoteName { get; private set; } = "";
    public string DisplayName { get; private set; } = "";
    public bool ReadOnlyMount { get; private set; }

    private string SelectedTag => (ProviderBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "onedrive";

    private void ProviderChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded) UpdateUi();
    }

    private void UpdateUi()
    {
        var tag = SelectedTag;
        WebDavUrlPanel.Visibility = tag == "webdav" ? Visibility.Visible : Visibility.Collapsed;
        CredentialsPanel.Visibility = tag is "koofr" or "webdav" ? Visibility.Visible : Visibility.Collapsed;
        UserLabel.Text = tag == "koofr" ? "KOOFR EMAIL" : "USERNAME";
        PassLabel.Text = tag == "koofr" ? "KOOFR APP PASSWORD (from Koofr Account → Preferences → Password)" : "PASSWORD";
        ConnectButton.Content = tag is "koofr" or "webdav" ? "Connect" : "Sign in in Browser";
    }

    private string NextName(string prefix)
    {
        var name = prefix;
        for (int i = 2; _host.Remotes.Any(r => r.Name == name); i++) name = prefix + i;
        return name;
    }

    private async void Connect(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        if (_host.Rclone is null) { ShowError("rclone was not found; see Diagnostics."); return; }

        var tag = SelectedTag;
        var display = tag switch
        {
            "onedrive" => "OneDrive",
            "dropbox" => "Dropbox",
            "yandex" => "Yandex Disk",
            "box" => "Box",
            "koofr" => "Koofr",
            "webdav" => "WebDAV",
            _ => tag
        };
        var remote = NextName(tag);
        _busy = true;
        _cts = new CancellationTokenSource();
        Status.Foreground = (System.Windows.Media.Brush)FindResource("Accent");
        ConnectButton.IsEnabled = false;
        ProviderBox.IsEnabled = false;
        Progress.Visibility = Visibility.Visible;
        var progress = new Progress<string>(m => Status.Text = m);
        try
        {
            if (tag == "koofr")
                await _host.Koofr.ConnectAsync(_host.Rclone, new KoofrConnector.Request(remote, UserBox.Text.Trim(), PassBox.Password), progress, _cts.Token);
            else if (tag == "webdav")
                await _host.WebDav.ConnectAsync(_host.Rclone, new WebDavConnector.Request(remote, UrlBox.Text.Trim(), UserBox.Text.Trim(), PassBox.Password), progress, _cts.Token);
            else
                await _host.OAuthCloud.ConnectAsync(_host.Rclone, new OAuthCloudConnector.Request(remote, tag, display), progress, _cts.Token);

            if (_host.Settings.EncryptRcloneConfig)
            {
                Status.Text = "Encrypting the saved login (Windows DPAPI)…";
                await _host.RcloneConfig.EnsureEncryptedAsync(_host.Rclone, _host.CpxPath, _cts.Token);
            }
            RemoteName = remote;
            DisplayName = display;
            ReadOnlyMount = ReadOnlyBox.IsChecked == true;
            PassBox.Clear();
            DialogResult = true;
        }
        catch (OperationCanceledException) { Status.Text = "Cancelled."; }
        catch (Exception ex) { ShowError(Redactor.Redact(ex.Message)); }
        finally
        {
            _busy = false;
            ConnectButton.IsEnabled = true;
            ProviderBox.IsEnabled = true;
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
