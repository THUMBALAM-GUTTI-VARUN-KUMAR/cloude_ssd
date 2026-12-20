using System.Diagnostics;
using System.Text.RegularExpressions;
using CloudPlayX.Diagnostics;
using Microsoft.Extensions.Logging;

namespace CloudPlayX.Mount;

internal static class RcloneRcHelper
{
    public static void ValidateRemoteName(string remoteName)
    {
        if (!Regex.IsMatch(remoteName, "^[A-Za-z0-9_\\-]{1,40}$"))
            throw new ArgumentException("Account name may only contain letters, digits, '-' and '_'.");
    }

    public static async Task WithRcdAsync(
        RcloneConfigService config,
        RcloneInfo rclone,
        Func<RcClient, Task> action,
        CancellationToken ct)
    {
        var port = RcClient.FindFreeLoopbackPort();
        var user = SecretStore.RandomToken(12);
        var pass = SecretStore.RandomToken(24);
        var env = new Dictionary<string, string?>(config.BaseEnvironment())
        {
            ["RCLONE_RC_USER"] = user,
            ["RCLONE_RC_PASS"] = pass
        };
        var runner = new RcloneRunner(rclone.Path, env);
        var psi = runner.CreateStartInfo(["rcd", "--rc-addr", $"127.0.0.1:{port}"]);
        using var proc = Process.Start(psi)!;
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();
        using var rc = new RcClient(port, user, pass, TimeSpan.FromMinutes(10));
        try
        {
            for (int i = 0; i < 50 && !await rc.PingAsync(ct); i++) await Task.Delay(100, ct);
            await action(rc);
        }
        finally
        {
            try { await rc.CallAsync("core/quit", null, CancellationToken.None, TimeSpan.FromSeconds(3)); } catch (Exception) { }
            if (!proc.WaitForExit(3000)) try { proc.Kill(true); } catch (InvalidOperationException) { }
        }
    }

    public static async Task VerifyOrDeleteAsync(RcClient rc, string remoteName, string providerName, ILogger log, CancellationToken ct)
    {
        try
        {
            var about = await rc.CallAsync("operations/about", new { fs = remoteName + ":" }, ct, TimeSpan.FromMinutes(1));
            log.LogInformation("{Provider} connected: quota total={Total} used={Used}", providerName, about["total"]?.ToString(), about["used"]?.ToString());
        }
        catch
        {
            try { await rc.CallAsync("config/delete", new { name = remoteName }, CancellationToken.None, TimeSpan.FromSeconds(10)); } catch (Exception) { }
            throw;
        }
    }
}

/// <summary>
/// Creates a MEGA remote through rclone's rc API (password is obscured by rclone and stored in the DPAPI-protected rclone.conf).
/// </summary>
public sealed class MegaConnector(RcloneConfigService config, ILogger<MegaConnector> log)
{
    public sealed record Request(string RemoteName, string Email, string Password, string? TwoFactorCode = null);

    public async Task ConnectAsync(RcloneInfo rclone, Request req, IProgress<string>? progress, CancellationToken ct)
    {
        RcloneRcHelper.ValidateRemoteName(req.RemoteName);
        if (string.IsNullOrWhiteSpace(req.Email)) throw new ArgumentException("MEGA email is required.");
        if (string.IsNullOrEmpty(req.Password)) throw new ArgumentException("MEGA password is required.");

        await RcloneRcHelper.WithRcdAsync(config, rclone, async rc =>
        {
            var parameters = new Dictionary<string, string>
            {
                ["user"] = req.Email.Trim(),
                ["pass"] = req.Password
            };
            if (!string.IsNullOrWhiteSpace(req.TwoFactorCode))
                parameters["2fa"] = req.TwoFactorCode.Trim();

            progress?.Report("Connecting to MEGA…");
            var node = await rc.CallAsync("config/create", new
            {
                name = req.RemoteName,
                type = "mega",
                parameters,
                opt = new { nonInteractive = true, obscure = true }
            }, ct);

            var err = node["Error"]?.GetValue<string>();
            if (!string.IsNullOrEmpty(err))
                throw new InvalidOperationException("MEGA setup failed: " + Redactor.Redact(err));

            progress?.Report("Verifying access to MEGA…");
            await RcloneRcHelper.VerifyOrDeleteAsync(rc, req.RemoteName, "MEGA", log, ct);
        }, ct);
    }
}

/// <summary>
/// Creates a pCloud remote through rclone's rc config state machine (browser OAuth).
/// </summary>
public sealed class PCloudConnector(RcloneConfigService config, ILogger<PCloudConnector> log)
{
    public sealed record Request(string RemoteName, string? ClientId = null, string? ClientSecret = null);

    public async Task ConnectAsync(RcloneInfo rclone, Request req, IProgress<string>? progress, CancellationToken ct)
    {
        RcloneRcHelper.ValidateRemoteName(req.RemoteName);

        await RcloneRcHelper.WithRcdAsync(config, rclone, async rc =>
        {
            var parameters = new Dictionary<string, string>();
            if (!string.IsNullOrWhiteSpace(req.ClientId) && !string.IsNullOrWhiteSpace(req.ClientSecret))
            {
                parameters["client_id"] = req.ClientId.Trim();
                parameters["client_secret"] = req.ClientSecret.Trim();
            }

            progress?.Report("Starting pCloud configuration…");
            var node = await rc.CallAsync("config/create", new
            {
                name = req.RemoteName,
                type = "pcloud",
                parameters,
                opt = new { nonInteractive = true, obscure = false }
            }, ct);

            for (int step = 0; step < 10; step++)
            {
                var state = node["State"]?.GetValue<string>() ?? "";
                var err = node["Error"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(err))
                    throw new InvalidOperationException("pCloud setup failed: " + Redactor.Redact(err));
                if (string.IsNullOrEmpty(state)) break;

                var option = node["Option"]?["Name"]?.GetValue<string>() ?? "";
                string answer = option switch
                {
                    "config_is_local" => "true",
                    _ => node["Option"]?["DefaultStr"]?.GetValue<string>() ?? ""
                };
                if (option == "config_is_local")
                    progress?.Report("Opening pCloud's sign-in page in your browser. Complete the login there; CLOUDPLAY X never sees your password.");
                else
                    progress?.Report($"Finishing configuration ({option})…");

                log.LogInformation("pCloud config step {Option}", option);
                node = await rc.CallAsync("config/update", new
                {
                    name = req.RemoteName,
                    parameters = new Dictionary<string, string>(),
                    opt = new { nonInteractive = true, obscure = false, @continue = true, state, result = answer }
                }, ct, TimeSpan.FromMinutes(10));
            }

            progress?.Report("Verifying access to pCloud…");
            await RcloneRcHelper.VerifyOrDeleteAsync(rc, req.RemoteName, "pCloud", log, ct);
        }, ct);
    }
}

/// <summary>
/// Generic browser-OAuth connector for rclone backends (OneDrive, Dropbox, Yandex Disk, Box).
/// </summary>
public sealed class OAuthCloudConnector(RcloneConfigService config, ILogger<OAuthCloudConnector> log)
{
    public sealed record Request(string RemoteName, string BackendType, string DisplayName);

    public async Task ConnectAsync(RcloneInfo rclone, Request req, IProgress<string>? progress, CancellationToken ct)
    {
        RcloneRcHelper.ValidateRemoteName(req.RemoteName);

        await RcloneRcHelper.WithRcdAsync(config, rclone, async rc =>
        {
            progress?.Report($"Starting {req.DisplayName} configuration…");
            var node = await rc.CallAsync("config/create", new
            {
                name = req.RemoteName,
                type = req.BackendType,
                parameters = new Dictionary<string, string>(),
                opt = new { nonInteractive = true, obscure = false }
            }, ct);

            for (int step = 0; step < 12; step++)
            {
                var state = node["State"]?.GetValue<string>() ?? "";
                var err = node["Error"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(err))
                    throw new InvalidOperationException($"{req.DisplayName} setup failed: " + Redactor.Redact(err));
                if (string.IsNullOrEmpty(state)) break;

                var option = node["Option"]?["Name"]?.GetValue<string>() ?? "";
                string answer = option switch
                {
                    "config_is_local" => "true",
                    "config_type" => "onedrive",
                    "config_driveid" => node["Option"]?["Examples"]?.AsArray().FirstOrDefault()?["Value"]?.GetValue<string>()
                                       ?? node["Option"]?["DefaultStr"]?.GetValue<string>() ?? "",
                    _ => node["Option"]?["DefaultStr"]?.GetValue<string>() ?? ""
                };
                if (option == "config_is_local")
                    progress?.Report($"Opening {req.DisplayName}'s sign-in page in your browser. Complete the login there; CLOUDPLAY X never sees your password.");
                else
                    progress?.Report($"Finishing configuration ({option})…");

                log.LogInformation("{Provider} config step {Option}", req.DisplayName, option);
                node = await rc.CallAsync("config/update", new
                {
                    name = req.RemoteName,
                    parameters = new Dictionary<string, string>(),
                    opt = new { nonInteractive = true, obscure = false, @continue = true, state, result = answer }
                }, ct, TimeSpan.FromMinutes(10));
            }

            progress?.Report($"Verifying access to {req.DisplayName}…");
            await RcloneRcHelper.VerifyOrDeleteAsync(rc, req.RemoteName, req.DisplayName, log, ct);
        }, ct);
    }
}

/// <summary>
/// Connects Koofr (10 GB free) using email + app password.
/// </summary>
public sealed class KoofrConnector(RcloneConfigService config, ILogger<KoofrConnector> log)
{
    public sealed record Request(string RemoteName, string Email, string AppPassword);

    public async Task ConnectAsync(RcloneInfo rclone, Request req, IProgress<string>? progress, CancellationToken ct)
    {
        RcloneRcHelper.ValidateRemoteName(req.RemoteName);
        if (string.IsNullOrWhiteSpace(req.Email)) throw new ArgumentException("Koofr email is required.");
        if (string.IsNullOrEmpty(req.AppPassword)) throw new ArgumentException("Koofr app password is required.");

        await RcloneRcHelper.WithRcdAsync(config, rclone, async rc =>
        {
            progress?.Report("Connecting to Koofr…");
            var node = await rc.CallAsync("config/create", new
            {
                name = req.RemoteName,
                type = "koofr",
                parameters = new Dictionary<string, string>
                {
                    ["provider"] = "koofr",
                    ["user"] = req.Email.Trim(),
                    ["password"] = req.AppPassword
                },
                opt = new { nonInteractive = true, obscure = true }
            }, ct);

            var err = node["Error"]?.GetValue<string>();
            if (!string.IsNullOrEmpty(err))
                throw new InvalidOperationException("Koofr setup failed: " + Redactor.Redact(err));

            progress?.Report("Verifying access to Koofr…");
            await RcloneRcHelper.VerifyOrDeleteAsync(rc, req.RemoteName, "Koofr", log, ct);
        }, ct);
    }
}

/// <summary>
/// Connects any WebDAV / Nextcloud / OwnCloud server.
/// </summary>
public sealed class WebDavConnector(RcloneConfigService config, ILogger<WebDavConnector> log)
{
    public sealed record Request(string RemoteName, string Url, string User, string Password, string Vendor = "other");

    public async Task ConnectAsync(RcloneInfo rclone, Request req, IProgress<string>? progress, CancellationToken ct)
    {
        RcloneRcHelper.ValidateRemoteName(req.RemoteName);
        if (!Uri.TryCreate(req.Url.Trim(), UriKind.Absolute, out _)) throw new ArgumentException("A valid WebDAV URL is required.");

        await RcloneRcHelper.WithRcdAsync(config, rclone, async rc =>
        {
            var parameters = new Dictionary<string, string>
            {
                ["url"] = req.Url.Trim(),
                ["vendor"] = req.Vendor
            };
            if (!string.IsNullOrWhiteSpace(req.User)) parameters["user"] = req.User.Trim();
            if (!string.IsNullOrEmpty(req.Password)) parameters["pass"] = req.Password;

            progress?.Report("Connecting to WebDAV…");
            var node = await rc.CallAsync("config/create", new
            {
                name = req.RemoteName,
                type = "webdav",
                parameters,
                opt = new { nonInteractive = true, obscure = true }
            }, ct);

            var err = node["Error"]?.GetValue<string>();
            if (!string.IsNullOrEmpty(err))
                throw new InvalidOperationException("WebDAV setup failed: " + Redactor.Redact(err));

            progress?.Report("Verifying WebDAV access…");
            await RcloneRcHelper.VerifyOrDeleteAsync(rc, req.RemoteName, "WebDAV", log, ct);
        }, ct);
    }
}

public enum MergeMode { Union, Combine }

/// <summary>
/// Merges multiple connected rclone remotes into a single virtual remote using rclone's 'union' (pooled space)
/// or 'combine' (one folder per cloud).
/// </summary>
public sealed class StorageMergeConnector(RcloneConfigService config, ILogger<StorageMergeConnector> log)
{
    public sealed record Request(string RemoteName, MergeMode Mode, IReadOnlyList<string> SourceRemotes);
    public sealed record MergeConfig(string RemoteName, MergeMode Mode, IReadOnlyList<string> SourceRemotes);

    public async Task<IReadOnlyList<MergeConfig>> GetMergeConfigsAsync(RcloneInfo rclone, CancellationToken ct = default)
    {
        if (!File.Exists(config.ConfigPath)) return [];
        var res = await config.CreateRunner(rclone).RunAsync(["config", "dump"], TimeSpan.FromSeconds(15), ct);
        if (!res.Success) return [];
        var root = System.Text.Json.Nodes.JsonNode.Parse(res.StdOut) as System.Text.Json.Nodes.JsonObject;
        if (root is null) return [];

        var list = new List<MergeConfig>();
        foreach (var kv in root)
        {
            if (kv.Value is not System.Text.Json.Nodes.JsonObject obj) continue;
            var type = obj["type"]?.GetValue<string>();
            if (type is not ("union" or "combine")) continue;
            var raw = obj["upstreams"]?.GetValue<string>() ?? "";
            var sources = ParseUpstreams(raw);
            list.Add(new MergeConfig(kv.Key, type == "combine" ? MergeMode.Combine : MergeMode.Union, sources));
        }
        return list;
    }

    private static List<string> ParseUpstreams(string raw)
    {
        var result = new List<string>();
        foreach (var token in raw.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            // "mega:" or "mega=mega:" -> "mega"
            var part = token.Contains('=') ? token[(token.IndexOf('=') + 1)..] : token;
            var colon = part.IndexOf(':');
            var name = colon > 0 ? part[..colon] : part.TrimEnd(':');
            if (!string.IsNullOrWhiteSpace(name)) result.Add(name);
        }
        return result;
    }

    public Task CreateAsync(RcloneInfo rclone, Request req, CancellationToken ct) =>
        SaveAsync(rclone, req, isUpdate: false, currentType: null, ct);

    public Task UpdateAsync(RcloneInfo rclone, Request req, string currentType, CancellationToken ct) =>
        SaveAsync(rclone, req, isUpdate: true, currentType: currentType, ct);

    private async Task SaveAsync(RcloneInfo rclone, Request req, bool isUpdate, string? currentType, CancellationToken ct)
    {
        RcloneRcHelper.ValidateRemoteName(req.RemoteName);
        if (req.SourceRemotes.Count < 2)
            throw new ArgumentException("Select at least 2 cloud storages to merge.");

        await RcloneRcHelper.WithRcdAsync(config, rclone, async rc =>
        {
            var type = req.Mode == MergeMode.Union ? "union" : "combine";
            var upstreams = req.Mode == MergeMode.Union
                ? string.Join(" ", req.SourceRemotes.Select(r => $"{r}:"))
                : string.Join(" ", req.SourceRemotes.Select(r => $"{r}={r}:"));

            var parameters = new Dictionary<string, string> { ["upstreams"] = upstreams };
            if (req.Mode == MergeMode.Union)
            {
                parameters["action_policy"] = "epall";
                parameters["create_policy"] = "mfs";
                parameters["search_policy"] = "ff";
            }

            if (isUpdate && string.Equals(type, currentType, StringComparison.OrdinalIgnoreCase))
            {
                var node = await rc.CallAsync("config/update", new
                {
                    name = req.RemoteName,
                    parameters,
                    opt = new { nonInteractive = true, obscure = false }
                }, ct);
                var err = node["Error"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(err))
                    throw new InvalidOperationException("Merge update failed: " + Redactor.Redact(err));
            }
            else
            {
                if (isUpdate)
                {
                    try { await rc.CallAsync("config/delete", new { name = req.RemoteName }, ct); } catch (Exception) { }
                }
                var node = await rc.CallAsync("config/create", new
                {
                    name = req.RemoteName,
                    type,
                    parameters,
                    opt = new { nonInteractive = true, obscure = false }
                }, ct);
                var err = node["Error"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(err))
                    throw new InvalidOperationException("Merge setup failed: " + Redactor.Redact(err));
            }

            log.LogInformation("{Action} {Type} remote {Name} over [{Sources}]", isUpdate ? "Updated" : "Created", type, req.RemoteName, string.Join(", ", req.SourceRemotes));
        }, ct);
    }
}
