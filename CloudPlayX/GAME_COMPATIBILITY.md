# Game compatibility (per title)

Only results from real, monitored runs are listed. "Verified" means the program ran from the cloud drive and finished
correctly. Filesystem feature results are in [COMPATIBILITY.md](COMPATIBILITY.md).

| Program | Source | Drive | Mode | Result | Notes |
|---|---|---|---|---|---|
| CPX Demo Game (DRM-free test workload, 384 MiB) | this repository | SimCloud via rclone http (70 Mbps / 80 ms) | Cloud Direct, Hybrid | **Verified** | cold load 20.3–21.0 s; after Optimize & Prepare 7.7–8.2 s; cached 0.15–0.27 s |
| CPX Demo Game | this repository | TeraBox (official-API mock, 70 Mbps) on `T:` | Cloud Direct | **Verified** | cold load 18.5–23.0 s, cached 0.23–0.31 s |
| CPX Demo Game imported with Mode C | this repository | TeraBox mock on `T:` | Cloud Direct via launcher | **Verified** | import verified byte by byte, exit 0 |
| `hostname.exe`, `where.exe` | Windows | SimCloud, TeraBox mock | direct execution | **Verified** | |
| Steam game download into a Steam library on the Google Drive drive | Steam | Google Drive `X:` (user's account) | Direct installation | **Failed** | stuck at "Stopping download" (pre-allocation and in-place rewrites) |
| Any commercial game | n/a | n/a | n/a | **Not tested** | no licensed game files were available in development |

## How to read the compatibility report in the app

The analyzer checks executables (PE architecture, missing DLLs), launcher dependencies (Steam, Epic, Ubisoft,
Rockstar), kernel anti-cheat (flagged *Requires local installation*), installers and engine markers. A report
without blockers is **not** a promise that a game runs. Only a monitored run of 60 s or more marks a mode as Verified.

## Large commercial games (research targets, not tested)

Games such as Cyberpunk 2077, GTA V and Black Myth: Wukong ship multi-GB archives (often larger than TeraBox Free's
4 GB per-file limit), use launchers, and some use anti-cheat. Expect: Google Drive possible in Cloud Direct/Hybrid if
the launcher allows it; TeraBox Free blocked by file size; anti-cheat titles local only.
