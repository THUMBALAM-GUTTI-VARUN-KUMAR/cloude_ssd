using System.Windows;
using System.Windows.Controls;
using CloudPlayX.App;
using CloudPlayX.Diagnostics;
using CloudPlayX.Mount;
using CloudPlayX.Providers;

namespace CloudPlayX.Desktop.Views;

public partial class CombineStoragesWindow : Window
{
    public sealed class SelectableRemote
    {
        public required string Name { get; init; }
        public required string Label { get; init; }
        public bool IsSelected { get; set; } = true;
    }

    private readonly AppHost _host;
    private readonly List<SelectableRemote> _items;
    private bool _busy;

    public CombineStoragesWindow(AppHost host)
    {
        _host = host;
        InitializeComponent();
        _items = host.Remotes
            .Where(r => !r.Name.EndsWith("-chunked", StringComparison.OrdinalIgnoreCase) && r.Type is not ("union" or "combine"))
            .Select(r => new SelectableRemote
            {
                Name = r.Name,
                Label = $"{r.Name} ({ProviderRegistry.ForBackend(r.Type)?.DisplayName ?? r.Type})"
            })
            .ToList();
        RemotesList.ItemsSource = _items;
        if (_items.Count < 2)
        {
            EmptyHint.Visibility = Visibility.Visible;
            CreateButton.IsEnabled = false;
        }
    }

    public string RemoteName { get; private set; } = "";
    public string DisplayName { get; private set; } = "";
    public bool ReadOnlyMount { get; private set; }
    public bool HideIndividualDrives { get; private set; }
    public IReadOnlyList<string> SelectedRemotes { get; private set; } = [];

    private string NextName(string prefix)
    {
        var name = prefix;
        for (int i = 2; _host.Remotes.Any(r => r.Name == name); i++) name = prefix + i;
        return name;
    }

    private async void Create(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        if (_host.Rclone is null) { ShowError("rclone was not found; see Diagnostics."); return; }

        var selected = _items.Where(x => x.IsSelected).Select(x => x.Name).ToList();
        if (selected.Count < 2) { ShowError("Select at least 2 cloud storages to merge."); return; }

        var modeTag = (ModeBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "union";
        var mode = modeTag == "combine" ? MergeMode.Combine : MergeMode.Union;
        var remote = NextName(modeTag);
        var display = string.IsNullOrWhiteSpace(NameBox.Text) ? "Combined Cloud" : NameBox.Text.Trim();

        _busy = true;
        CreateButton.IsEnabled = false;
        Progress.Visibility = Visibility.Visible;
        Status.Foreground = (System.Windows.Media.Brush)FindResource("Accent");
        Status.Text = "Creating combined drive configuration…";
        try
        {
            await _host.StorageMerge.CreateAsync(_host.Rclone, new StorageMergeConnector.Request(remote, mode, selected), CancellationToken.None);
            if (_host.Settings.EncryptRcloneConfig)
                await _host.RcloneConfig.EnsureEncryptedAsync(_host.Rclone, _host.CpxPath, CancellationToken.None);

            RemoteName = remote;
            DisplayName = display;
            ReadOnlyMount = ReadOnlyBox.IsChecked == true;
            HideIndividualDrives = HideIndividualBox.IsChecked == true;
            SelectedRemotes = selected;
            DialogResult = true;
        }
        catch (Exception ex) { ShowError(Redactor.Redact(ex.Message)); }
        finally
        {
            _busy = false;
            CreateButton.IsEnabled = true;
            Progress.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowError(string text)
    {
        Status.Foreground = (System.Windows.Media.Brush)FindResource("Danger");
        Status.Text = text;
    }

    private void Cancel(object sender, RoutedEventArgs e) => DialogResult = false;
}
