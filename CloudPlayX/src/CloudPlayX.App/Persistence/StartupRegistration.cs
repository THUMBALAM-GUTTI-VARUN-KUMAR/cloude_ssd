using CloudPlayX.Core;
using Microsoft.Win32;

namespace CloudPlayX.App.Persistence;

public enum StartupState { NotRegistered, Registered, DisabledInWindows, PointsElsewhere }

/// <summary>
/// Per-user logon startup of the CLOUDPLAY X agent through HKCU\...\CurrentVersion\Run. This starts the agent when the
/// user signs in to Windows — not before sign-in: saved logins are DPAPI-protected for this user and drive letters
/// belong to the user's logon session, so a pre-login service could neither decrypt them nor show the drive to the user.
/// The command line carries no secrets.
/// </summary>
public sealed class StartupRegistration
{
    public const string DefaultRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    public const string ValueName = "CloudPlayX Cloud SSD";

    private readonly string _runKey;
    private readonly string _approvedKey;

    /// <param name="runKey">HKCU sub-key; tests pass a private key so the real Run list is never touched.</param>
    public StartupRegistration(string runKey = DefaultRunKey, string approvedKey = ApprovedKey)
    {
        _runKey = runKey;
        _approvedKey = approvedKey;
    }

    public static string AgentPath => Path.Combine(AppPaths.AppDirectory, "CloudPlayX.Agent.exe");

    /// <summary>Command line for the Run entry. A non-default data folder is passed explicitly (no environment at logon).</summary>
    public static string CommandFor(string agentExe, AppPaths paths)
    {
        var cmd = $"\"{agentExe}\" --logon";
        if (!string.Equals(Path.GetFullPath(paths.DataRoot).TrimEnd('\\'), Path.GetFullPath(DefaultDataRoot).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            cmd += $" --home \"{paths.DataRoot.TrimEnd('\\')}\"";
        return cmd;
    }

    private static string DefaultDataRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CloudPlayX");

    public void Register(string command)
    {
        using var k = Registry.CurrentUser.CreateSubKey(_runKey, writable: true);
        k.SetValue(ValueName, command, RegistryValueKind.String);
        EnsureApproved();
    }

    /// <summary>
    /// Records the entry as "enabled" in Windows' Startup-apps list when Windows has no choice recorded for it yet.
    /// Measured on the user's PC (2026-10-20, Windows 11 25H2): at sign-in Windows ran only Run entries marked enabled
    /// (byte 0x02) and skipped entries without a mark, including CLOUDPLAY X's. The user turned the drive's startup on in
    /// CLOUDPLAY X, so this records that choice; an existing "disabled" mark (the user's choice in Task Manager) is
    /// never changed.
    /// </summary>
    public void EnsureApproved()
    {
        using var k = Registry.CurrentUser.CreateSubKey(_approvedKey, writable: true);
        if (k.GetValue(ValueName) is byte[] { Length: > 0 }) return;
        k.SetValue(ValueName, new byte[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, RegistryValueKind.Binary);
    }

    public bool HasApprovalMark()
    {
        using var k = Registry.CurrentUser.OpenSubKey(_approvedKey);
        return k?.GetValue(ValueName) is byte[] { Length: > 0 };
    }

    public void Unregister()
    {
        using var k = Registry.CurrentUser.OpenSubKey(_runKey, writable: true);
        k?.DeleteValue(ValueName, throwOnMissingValue: false);
        using var a = Registry.CurrentUser.OpenSubKey(_approvedKey, writable: true);
        a?.DeleteValue(ValueName, throwOnMissingValue: false); // our own entry is gone, so is its mark
    }

    public string? RegisteredCommand()
    {
        using var k = Registry.CurrentUser.OpenSubKey(_runKey);
        return k?.GetValue(ValueName) as string;
    }

    /// <summary>Setup upgrades an existing entry without enabling startup or losing portable-profile arguments.</summary>
    public bool RepointExistingAgent(string agentExe)
    {
        var old = RegisteredCommand();
        if (old == null) return false;
        var match = System.Text.RegularExpressions.Regex.Match(old,
            "^\\s*(?:\"[^\"]*CloudPlayX\\.Agent\\.exe\"|\\S*CloudPlayX\\.Agent\\.exe)(?<args>\\s.*)?$",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!match.Success) return false;
        Register($"\"{agentExe}\"" + match.Groups["args"].Value);
        return true;
    }

    public StartupState State(string expectedCommand)
    {
        var cmd = RegisteredCommand();
        if (cmd is null) return StartupState.NotRegistered;
        if (!string.Equals(cmd, expectedCommand, StringComparison.OrdinalIgnoreCase)) return StartupState.PointsElsewhere;
        return DisabledByUser() ? StartupState.DisabledInWindows : StartupState.Registered;
    }

    /// <summary>
    /// Task Manager → Startup apps (and Settings → Apps → Startup) record a user's "Disabled" choice in StartupApproved;
    /// the first byte is odd (0x03/0x01) when disabled. CLOUDPLAY X reports this and never overrides the user's choice.
    /// </summary>
    public bool DisabledByUser()
    {
        using var k = Registry.CurrentUser.OpenSubKey(_approvedKey);
        return k?.GetValue(ValueName) is byte[] { Length: > 0 } b && (b[0] & 1) == 1;
    }
}
