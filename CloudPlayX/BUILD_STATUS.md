# Build status — CLOUDPLAY X 0.8.0

Categories: **Verified** = implemented and verified by a real run on this PC · **Verified (mock)** = verified end to
end, with the cloud provider replaced by a faithful local implementation of its documented API · **Unverified** =
implemented but not exercised · **Partial** = partially implemented · **Blocked** = blocked by an external
requirement · **Unsupported** = deliberately not offered.

Environment: Windows 11 Pro 25H2, non-admin user, Developer Mode on, i3-10105F, 16 GB, WinFsp 2025, rclone 1.75.2,
.NET 10.0.3. Results: [TEST_REPORT.md](TEST_REPORT.md).

## Part 2 acceptance gates (2026-10-19)

| Gate | Status | Evidence |
|---|---|---|
| A — TeraBox provider (real account) | **Passed** for the website connection | `cpx terabox-probe`: 0 failures. Ranges exact, listing, overwrite, rename/move/copy/delete, missing object, Unicode names. Speed measured (≈1 MB/s account cap). Pagination over 100 entries and > 4 GiB offsets not yet run on the real account |
| B — filesystem | **Passed** (mock + SimCloud) | real WinFsp drive over website transport and over chunker (20 MiB plan limit); random/boundary reads exact on cold cache; fault injection (wrong range, truncation, throttled connection, changed object) never yields wrong bytes |
| C — lifecycle (Keep Cloud SSD Permanent) | **Partly passed** | hand-over, agent crash, rclone crash, busy letter, offline start, duplicate agent, idle-only off, real-window close/reopen. **Not yet:** real Windows restart, sleep/resume, administrator visibility |
| D — AAA game | **Not started** | needs the game imported (≈6–8 h upload) and played with PresentMon; procedure in docs/PART2_GUIDE.md §6. On the measured ≈1 MB/s, live streaming will not be smooth; prepared or fully cached play is the realistic path |

## Foundation

| Feature | Status | Notes |
|---|---|---|
| Desktop app (WPF, 8 pages, dialogs), CLI `cpx`, installer `setup.exe` | Verified | setup.exe install, upgrade and uninstall tested on this PC (not on a clean PC) |
| rclone + WinFsp mount, real drive letters, integrity | Verified | SHA-256 checks in the integration suite |
| Settings, logging, redaction, DPAPI secrets | Verified | |

## Providers

| Feature | Status | Notes |
|---|---|---|
| Google Drive: sign-in (own key or rclone's shared client), mount, read/write | Verified (manual) | Used by the user on this PC; Drive API enablement and test-user errors handled. Not in the automated suite (needs an account) |
| **TeraBox via official Open Platform** (device-code login, bridge, `T:`) | Verified (mock) / Blocked | Everything works against the documented-API mock; a real account needs TeraBox-issued developer credentials. See TERABOX_INTEGRATION.md |
| **TeraBox via website session (unofficial, Part 2)**: WebView2 sign-in, `TeraBoxWebApi`, same bridge | **Verified on the real account** (sign-in, T: with real quota, probe 0 failures) | Chosen by the account owner despite TeraBox's terms (2026-10-19). Unit tests plus a real WinFsp drive over the website-surface mock; needs `cpx terabox-probe` on the real account |
| Bridge upstream validation (Content-Range, length, total size), resume after truncation, 429/5xx backoff | Verified (unit, fault injection) | wrong offset / missing Content-Range / changed size → 502, never bytes; truncated body resumed exactly |
| `cpx terabox-probe` capability report (redacted JSON + Markdown) | Verified (mock) | ranges, link reuse, latency p50/p95/p99 at concurrency 1/2/4, overwrite during read, pagination, empty file, cleanup |
| TeraBox via third-party rclone forks (rclone-extra binaries) | Not used | the same website interface is implemented inside the bridge instead, so rclone stays the official, checksum-verified build |
| Capacity reporting (TeraBox quota → Explorer) | Verified (mock) | |
| OneDrive / Dropbox / S3 / NAS via rclone | Unverified | |

## Drive and cache

| Feature | Status | Notes |
|---|---|---|
| Browse, open, create folders, write, rename, move, atomic replace, delete | Verified (Google sim + TeraBox mock) | |
| Random access, large logical files (>2 GiB offsets), multiple handles | Verified | sparse 3 GiB test file; concurrent readers |
| Cache budget, reserve, eviction, pinning, physical usage | Verified | |
| Write-back, pending-upload recovery, unmount waits for uploads | Verified | |
| Offline: cached data readable, uncached reads fail cleanly, recovery | Verified | TeraBox outage test: I/O error after about 2 min, then correct data |
| Token expiry / refresh during use (TeraBox) | Verified (mock) | |
| Refresh listing picks up files added by other apps | Verified | Fixed: rclone 1.75.2 `vfs/forget` alone left folders stale; now recursive `vfs/refresh` |
| Memory mapping, byte-range locks across processes | Partial | See COMPATIBILITY.md; cross-process locks not reliable on rclone mounts |

## Keep Cloud SSD Permanent (Part 2)

| Feature | Status | Notes |
|---|---|---|
| Toggle per drive, fixed letter, HKCU Run sign-in entry, Task Manager "disabled" detection | Verified (automated) | `PersistenceTests`, `StartupRegistrationTests` (private registry key) |
| Window close → background agent adopts the running drive; window open → agent releases it | Verified (automated) | 0 ms of missing drive letter measured during both hand-overs |
| Agent worker crash → supervisor restart → re-attach | Verified (automated) | drive stayed visible |
| rclone crash while only the agent runs → restart on the same letter | Verified (automated) | drive back after ~2.8 s |
| Sign-in start with the letter taken / cloud offline → waits, then mounts on its own letter | Verified (automated) | `subst` held the letter; SimCloud offline |
| Duplicate agent prevention; `cpx agent stop` unmounts and exits | Verified (automated) | |
| OFF: unmount only when idle, "Unmount pending" | Verified (automated, AppHost) | the toggle dialog itself not yet clicked through by UI Automation |
| Real window: close → agent, reopen → app, `cpx agent stop` | Verified (scripted real WPF app) | private data folder + SimCloud; 0 samples with the drive missing |
| Real Windows restart / sign-out / sleep-resume | Unverified | needs a coordinated reboot with the user |
| Drive visible to administrator (elevated) programs | Unverified | expected not visible without Windows' EnableLinkedConnections (not set on this PC) |
| Installer: agent published, stopped gracefully on upgrade/uninstall, Run entry removed | Built, not install-tested | `CloudPlayX-0.9.0-setup.exe` built 2026-10-20 (includes CloudPlayX.Agent.exe; published `cpx deps` smoke test passed) |

## Game installation

| Feature | Status | Notes |
|---|---|---|
| Mode A: direct installer/launcher writes to the drive | Partial | Writes work; **Steam download to the Google Drive drive failed** (stuck "Stopping download"). Not recommended |
| Mode B: managed staging with pipelined upload | Partial | Use local install + Mode C; chunked installer capture not implemented |
| **Mode C: import installed game** (hash, resumable upload, verify, manifest, add to library) | Verified (mock) | 384 MiB demo game into TeraBox mock, byte-verified, resumed, launched from T: |
| Local copy deletion after import | Unverified | Recycle Bin only, double confirmation; not automated |
| Mode D: full local fallback | Unverified | |
| **Large files on TeraBox (chunked, 1 GiB parts; Part 2 M3)** | Verified (real drive, mock with a 20 MiB plan limit) / real account pending | `TeraBoxChunkedDriveTests`; see LARGE_FILE_VIRTUALIZATION.md |
| **Fully cached mode** (whole game into the cache, verified in rclone's index; Part 2 M4) | Verified (real drive, SimCloud) | `FullCacheTests`: complete, verified, readable offline; UI: Game Library → Fully cache… (space check, time estimate, stop) |
| Local footprint figures (cloud library, cache, upload staging, Hybrid copies, total, saved) | Implemented | Smart Cache page |

## Launching and streaming

| Feature | Status | Notes |
|---|---|---|
| Launcher, process monitoring, diagnostics; Cloud Direct, Hybrid | Verified | DRM-free demo game, from SimCloud and from `T:` |
| Telemetry, profiles, predictors, P0–P3 scheduler, Optimize & Prepare | Verified | Measured gains in PERFORMANCE_BENCHMARKS.md |
| Universal mode (access patterns) | Verified | |
| Game-Aware mode (region telemetry protocol) | Partial | Unit-tested with synthetic telemetry; no authorized game plugin exists |
| Commercial games, Steam/Epic library on a cloud drive | Blocked | No licensed games available for testing; Steam-on-drive failed in the user's test |

## Release

| Feature | Status | Notes |
|---|---|---|
| Self-contained setup.exe with bundled signed WinFsp MSI | Verified | WinFsp auto-install path not tested (already installed here) |
| Code signing | Unsupported | Needs a certificate |
