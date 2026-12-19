# Validation: 0.9.13

2026-10-21, Windows x64 / WinFsp 2.1.25156.

- 127/127 unit tests passed, including deterministic throttling retries, disk-reserve refusal/retry, temporary staging cleanup and Steam library registration/write probes.
- 4/4 TeraBoxChunkedDrive integration tests passed through real WinFsp mounts using the simulated TeraBox server: delayed-cloud close, crash restoration, chunked cold random reads and sparse reservation markers.
- Desktop, CLI and agent published self-contained for win-x64.
- Microsoft WebView2 bootstrapper verified with WinVerifyTrust (status 0, Microsoft Corporation).

Live installation and download observations are recorded below after deployment. A fresh Windows VM and completed GTA gameplay have not yet been tested.

## Live deployment

- Setup exited 0, logged successful installation and no Windows restart requirement.
- UI reports v0.9.13 and mounted T:. Installed native driver SHA256 remains `7a3a7eb8d19d8806d2ff2625e7b81112cb216ae243d0832e0867ff99a39807bf`.
- Set up in Steam successfully created/flushed/renamed/read/deleted its probe and reported that Steam already recognises `T:\SteamLibrary`.
- Steam PID stayed 16932 throughout upgrade and resume; no Steam restart or manifest edits.
- GTA V Enhanced resumed from preserved progress and advanced from 33.1 GB to over 33.6 GB / 92.8 GB at 74–78.5 Mbps. A subsequent pause was visibly complete within 5.6 seconds; resumed again afterward.
- Smart Cache shows preserved interrupted writes in local footprint. Five older incomplete writes remain separately preserved to avoid overwriting newer Steam data.
- D: free space was about 34.6 GiB immediately before resuming. Recovery backup reclaimed 20.819 GiB, with SHA256 verification before replacing expanded originals.
