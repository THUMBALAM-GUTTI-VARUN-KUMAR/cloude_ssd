using System.Windows;
using System.Windows.Controls;
using CloudPlayX.App;
using CloudPlayX.Core;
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
        public bool IsSelected { get; set; }
    }

    private readonly AppHost _host;
    private readonly MountDefinition? _editingMount;
    private List<SelectableRemote> _items = [];
    private string? _editingCurrentType;
    private bool _busy;

    public CombineStoragesWindow(AppHost host, MountDefinition? editingMount = null)
    {
        _host = host;
        _editingMount = editingMount;
        InitializeComponent();
        if (_editingMount != null)
        {
            Title = "Edit Combined Drive";
            HeaderTitle.Text = "Edit Combined Drive";
            NameBox.Text = _editingMount.DisplayName;
            ReadOnlyBox.IsChecked = _editingMount.ReadOnly;
            CreateButton.Content = "Save & Remount";
        }
        Loaded += OnLoaded;
    }

    public string RemoteName { get; private set; } = "";
    public string DisplayName { get; private set; } = "";
    public bool ReadOnlyMount { get; private set; }
    public bool HideIndividualDrives { get; private set; }
    public IReadOnlyList<string> SelectedRemotes { get; private set; } = [];

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        var configs = _host.Rclone is null ? [] : await _host.StorageMerge.GetMergeConfigsAsync(_host.Rclone);
        var editingRemote = _editingMount?.RemoteName;
        var current = editingRemote != null
            ? configs.FirstOrDefault(c => c.RemoteName.Equals(editingRemote, StringComparison.OrdinalIgnoreCase))
            : null;

        if (current != null)
        {
            _editingCurrentType = current.Mode == MergeMode.Combine ? "combine" : "union";
            ModeBox.SelectedIndex = current.Mode == MergeMode.Combine ? 1 : 0;
        }

        var usedByOthers = new HashSet<string>(
            configs
                .Where(c => editingRemote == null || !c.RemoteName.Equals(editingRemote, StringComparison.OrdinalIgnoreCase))
                .SelectMany(c => c.SourceRemotes),
            StringComparer.OrdinalIgnoreCase);

        var currentSet = new HashSet<string>(current?.SourceRemotes ?? [], StringComparer.OrdinalIgnoreCase);

        _items = _host.Remotes
            .Where(r => !r.Name.EndsWith("-chunked", StringComparison.OrdinalIgnoreCase)
                        && r.Type is not ("union" or "combine")
                        && !usedByOthers.Contains(r.Name))
            .Select(r => new SelectableRemote
            {
                Name = r.Name,
                Label = $"{r.Name} ({ProviderRegistry.ForBackend(r.Type)?.DisplayName ?? r.Type})",
                IsSelected = current != null ? currentSet.Contains(r.Name) : true
            })
            .ToList();

        RemotesList.ItemsSource = _items;
        if (_items.Count < 2)
        {
            EmptyHint.Text = usedByOthers.Count > 0
                ? "All available accounts are already used in a combined drive. Use 'Edit Merge' on your combined drive, or connect more accounts first."
                : "Connect at least 2 cloud accounts first (e.g. Google Drive, MEGA, pCloud, TeraBox) before merging.";
            EmptyHint.Visibility = Visibility.Visible;
            CreateButton.IsEnabled = false;
        }
    }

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
        var remote = _editingMount?.RemoteName ?? NextName(modeTag);
        var display = string.IsNullOrWhiteSpace(NameBox.Text) ? "Combined Cloud" : NameBox.Text.Trim();

        _busy = true;
        CreateButton.IsEnabled = false;
        Progress.Visibility = Visibility.Visible;
        Status.Foreground = (System.Windows.Media.Brush)FindResource("Accent");
        Status.Text = _editingMount != null ? "Updating combined drive configuration…" : "Creating combined drive configuration…";
        try
        {
            var req = new StorageMergeConnector.Request(remote, mode, selected);
            if (_editingMount != null)
                await _host.StorageMerge.UpdateAsync(_host.Rclone, req, _editingCurrentType ?? modeTag, CancellationToken.None);
            else
                await _host.StorageMerge.CreateAsync(_host.Rclone, req, CancellationToken.None);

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
