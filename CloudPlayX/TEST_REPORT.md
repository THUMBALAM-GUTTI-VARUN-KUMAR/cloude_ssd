# Test report — CLOUDPLAY X 0.8.0

All tests below were **actually executed** on the development PC (Windows 11 Pro 25H2, non-admin user, Developer Mode
on, Intel i3-10105F, 16 GB RAM, WinFsp 2.1.25156, rclone v1.75.2, .NET 10.0.3). Nothing was run on a clean machine or
in CI. **No real TeraBox account was used**: TeraBox tests run against `TeraBoxMockServer`, an implementation of
TeraBox's documented Open Platform API.

## Part 2, milestones 2–4: TeraBox website connection, large files, cache modes (2026-10-19/20, 0.9.0)

Integration tests were run with `CPX_TEST_ROOT=D:\cpx-it`.

| Suite / check | Result |
|---|---|
| Unit tests | **80 / 80 passed** (12 TeraBox official, 11 website/bridge incl. fault injection, 3 probe) |
| Full integration suite (44 tests) | 42 passed, 2 failed in the first run. Both are in `TeraBoxDriveTests`; both passed after the fix below (7 / 7) |
| Real TeraBox account: sign-in in the app (WebView2) | **passed**: session stored with DPAPI, T: mounted with the real 1 TB quota; a write through T: reached TeraBox and a delete removed it |
| Real TeraBox account: `cpx terabox-probe` | **0 failures** (run 3). Runs 1–2 found three real bugs, all fixed (TERABOX_INTEGRATION.md §0) |
| Real TeraBox account: `--throughput` | ≈1 MB/s account cap; 4/8/16 parallel streams 0.99/0.92/1.06 MB/s; every reassembled copy hash-exact |
| Large files (chunker, mock with a 20 MiB plan limit) | passed: parts within the limit, one logical file, cold reads exact |
| Fully cached | passed: complete, verified in rclone's index, readable offline |
| Real game (Gate D) | **not run**: needs the game imported and played; see docs/PART2_GUIDE.md §6 |

### Bugs found and fixed

1. **Upload replies with an invalid charset.** Upload replies carry a charset .NET rejects, so every upload failed (real account). TeraBox replies are now decoded as UTF-8.
2. **0 bytes in the create reply.** For a correctly stored multi-shard file, the create reply reported 0 bytes (real account). The connector now checks the stored entry instead.
3. **Download links refused (403).** The session cookie was withheld from the download host (real account). It is now sent with the first request to a link TeraBox issued, and on redirects only to TeraBox's domains.
4. **Per-item batch errors.** errno 12 with per-item errors was treated as a failure of the whole call (found by the probe on the mock). Per-item results are now read.
5. **Mock replace while reading.** The mock could not replace a file while it was being read; it now renames the old version away, as a cloud store does.
6. **Throttled connections.** A long download connection slowed to ~14 KB/s (real account). The bridge now replaces stalled or crawling connections and resumes at the exact offset (fault-injection test).
7. **Outage handling too slow.** The new resume logic also retried "cannot connect", so an offline read took over 3 minutes to fail. Connection failures now give up after 2 tries, and the outage read fails in about 2 minutes as before.
8. **Blank capacity in Explorer.** Explorer showed no capacity for T: because it asked before the quota had arrived. The bridge now fetches the quota at start-up and keeps the last known value.
9. **Restart loop on an expired login.** An expired Google login was restarted 5 times in a row. Login failures are no longer auto-restarted.
10. **Test wait-loop filter.** A wait loop in the chunked-drive test never matched the final part names, so it always waited the full 180 s. Fixed.

`Executable_and_DRM_free_demo_game_run_from_T` failed once in the busy full run (the game exited 0 but wrote no results file). It passed on the re-run; the cause is not known.

## Part 2, milestone 1: Keep Cloud SSD Permanent (2026-10-19, branch `part2-terabox-permanent`)

Same PC. Integration tests were run with `CPX_TEST_ROOT=D:\cpx-it` (NVMe), because the repository drive H: has under
6 GB free.

| Suite / check | Result |
|---|---|
| Unit tests | **66 / 66 passed** |
| Persistence tests (new, real rclone + WinFsp + `CloudPlayX.Agent.exe`) | **4 / 4 passed** |
| Full integration suite | **41 / 41**. The full run gave 38 passed and 3 failed; all 3 passed when re-run alone (details below) |
| Real WPF window (scripted, private data folder, local SimCloud) | **passed**: app restores the permanent drive → window close (no dialog) → agent adopts (**0** samples with the drive missing, 100 ms polling) → app reopened takes it back → second close → `cpx agent stop` unmounts |
| Real Windows restart / sign-out / sleep | **not run**; needs a coordinated reboot |
| Elevated (administrator) program sees the drive | **not run**; needs a UAC prompt. This PC uses a split admin token and EnableLinkedConnections is not set |

Measured in the persistence tests:
- **Hand-over:** app → agent and agent → app: 0 ms with the drive letter missing.
- **Agent crash:** worker killed → supervisor restarted it → it re-attached. The drive stayed visible.
- **rclone crash:** rclone killed while only the agent ran → mount restarted on the same letter in ~2.8 s (drive missing ~2.4 s).
- **Sign-in start with a busy letter:** another drive held the letter (`subst`) and the cloud was offline. The agent reported the conflict, did not take another letter, and mounted on its own letter once both cleared.
- **Duplicate agent:** a second agent exited immediately.
- **Toggle OFF while busy:** a drive read within the idle window was reported as busy ("files on the drive are being read") and unmounted only after it became idle (7.1 s).

### Bugs found and fixed

1. **Agent worker crashed when started from the app folder** (real-window check): `FileNotFoundException`
   for `Microsoft.Win32.SystemEvents`. The WPF app's folder takes that assembly from the Windows Desktop framework, but
   the agent's runtime configuration did not load that framework.
   - Fix: the agent now references `Microsoft.WindowsDesktop.App`.
   - Worker crashes now go to `logs\agent-crash-*.log`.
   - The supervisor gives up after 6 crashes in a row that each happen right after start, instead of retrying forever.
2. **Test interference:** the first full run aborted with an in-page error in `Memory_mapped_read_matches_source`.
   - Cause: the new tests ran in parallel with the mount tests and used `subst /d` on a letter another test's mount could also take.
   - Fix: the persistence tests now run alone (non-parallel collection), use letters K–P, and remove only their own subst mapping.
   - The full run then passed that test.
3. **Full-run failures that were not regressions:**
   - Two game tests needed the demo game installed in the new `D:\cpx-it` dataset. That setup step is documented below.
   - `Low_disk_space_triggers_eviction_through_min_free_space` was flaky: the range index was emptied, but sparse allocation lingered longer than the test waits. It passed on re-run.

## Summary (0.8.0, 2026-10-12)

| Suite | Result |
|---|---|
| Unit tests (`tests/CloudPlayX.Tests`) | **66 / 66 passed** (incl. 13 TeraBox client/bridge tests against the mock) |
| Integration tests (real rclone + WinFsp mounts) | **37 / 37** — full run: 35 passed, 2 failed only in test cleanup (double dispose); fixed (dispose made idempotent) and both re-run: passed |
| TeraBox `T:` drive (7 tests) | passed: writes reach the cloud intact, cold/random reads byte-exact, rename/move/atomic replace/delete, capacity = quota, exe + demo game from `T:`, token refresh, over-limit file kept and not split, outage fails cleanly then recovers |
| TeraBox app flow (2 tests) | passed: login → bridge process → mount → restart with drive kept → shutdown; import 384 MiB game (byte-verified), resume (3.0 s, 5 API calls), launch from `T:` (exit 0) |
| Large-file virtualization (chunker) | passed: 50 MiB → 7 chunks; 43 boundary/random reads + SHA-256 exact on a cold cache |
| Off-screen render of new dialogs (Connect TeraBox, Import game, Connect Google) | passed after fixing the drive picker label |
| Google Drive end-to-end | **manual only** (user's account on this PC); not automated |
| Real TeraBox account | **not run** — needs TeraBox-issued developer credentials |
| Commercial games | **not run** — no licensed game files available |

### Bugs found and fixed in 0.8.0 testing

1. **Refresh listing did not show files added by other apps**: rclone 1.75.2 `vfs/forget` does not re-read
   folders that were already listed. Refresh now uses a recursive `vfs/refresh`; imports refresh the affected folder
   level by level.
2. `rclone listremotes --long` prints the remote description after the type; the type parser now takes only the
   first word.
3. The bridge answered MKCOL/PUT under a missing parent with 404; WebDAV requires 409 (rclone then creates parents).
4. Multipart field quoting in shard uploads (`name="file"`), matching the document's curl examples.
5. Test artifacts (game copies, mock clouds) were not deleted and **filled drive H:**; tests now clean up, and the
   leftovers were removed.
6. Import window drive picker showed a type name instead of the drive name.
## How to reproduce

```bash
dotnet test tests/CloudPlayX.Tests
```

The integration suite creates a ~0.9 GB dataset under `.work/it/` on the first run. The end-to-end game test needs
the demo game copied into that dataset:

```bash
dotnet build tests/CpxDemoGame -c Release
```

```bash
powershell -Command "$g='.work/it/dataset/Games/CPX Demo Game'; New-Item -ItemType Directory -Force $g; Copy-Item tests/CpxDemoGame/bin/Release/net10.0-windows/* $g -Exclude *.pdb; & \"$g/CpxDemoGame.exe\" --generate $g"
```

```bash
dotnet test tests/CloudPlayX.IntegrationTests
```

## Unit tests (52)

Units (Mbps vs MB/s, size parsing, block math), settings round trip and corrupt-file recovery, redaction of tokens /
client secrets / rc passwords / query secrets, DPAPI round trip and fail-closed, rclone log parser on **lines captured
from rclone 1.75.2** (offsets, hit/miss, wait time, EOF, errors, rate-limit and auth classification, attribution of
prefetch reads), mount flag builder (safe defaults, unsupported flags → warnings, blocked dangerous extra flags),
drive-letter allocation, cache inspector on rclone metadata, disk-safety decisions, marker-guarded cache clearing,
prefetch queue (priority order, dedupe, in-place upgrade, cancellation, TTL, budget, drop notifications, explicit
requests), scheduling policy (P0 protection), network governor (bandwidth-delay concurrency), Markov / sequential /
startup predictors, accounting and auto-disable, SQLite profile store, simulator determinism and SSD/cold sanity,
warm-profile improvement in simulation, Game-Aware region validation, neighbour scheduling, fast-travel cancellation,
heading weighting, and a real named-pipe telemetry round trip.

## Integration tests (27) — real mounts

| Test | Result | Measured detail |
|---|---|---|
| Drive visible, directory listing, Unicode/spaces | ✅ | `X:` fixed drive, WinFsp |
| Whole-file SHA-256 matches source | ✅ | |
| 40 random range reads match source bytes | ✅ | |
| Offsets beyond 2 GiB in a 3 GiB sparse file | ✅ | |
| Partial reads create a sparse cache; warm reads use no network | ✅ | 3 × 64 KiB cold reads fetched ~0.9 MiB; warm reads: 0 bytes, telemetry reported hits |
| Multiple concurrent handles | ✅ | |
| Memory-mapped read | ✅ | |
| File locking characterized | ✅ | behaviour recorded in `.work/it/locking-result.txt` |
| Executables launch from the drive | ✅ | `where.exe`, `hostname.exe` |
| Metadata (size, mtime) | ✅ | |
| Cache reused after unmount/remount | ✅ | **0 bytes** re-downloaded |
| rclone crash → automatic restart, data correct | ✅ | recovered in ~3 s |
| LRU eviction at `--vfs-cache-max-size` | ✅ | oldest file evicted, newest kept, cloud original untouched |
| Low disk space → eviction via min-free-space | ✅ | range index emptied |
| Remote file change → stale data not served | ✅ | |
| Offline: uncached read fails, cached read works, recovery | ✅ | error after 0.1 s; correct data after reconnect |
| Transient HTTP 503/429 and dropped connections | ✅ | all bytes correct with injected faults |
| Cold throughput at 10/30/70/100/500 Mbps | ✅ | 9.2 / 29.3 / 69.8 / 100.2 / 493 Mbps achieved |
| Read-only mount rejects writes | ✅ | creates fail with EROFS; DeleteFile reports success but file survives |
| Writes, rename, mkdir, delete reach the remote | ✅ | |
| Pending uploads survive an rclone crash | ✅ | uploaded after restart |
| End-to-end demo game flow | ✅ | see below |

### End-to-end game flow (AppHost + demo game, SimCloud 70 Mbps / 80 ms)

| Step | Result |
|---|---|
| Add game from the drive | exe detected, "No blockers found", Hybrid recommended |
| Launch 1, cold, Cloud Direct | load 20.3 s, 115 MiB from cloud, profile saved |
| Launch 2, new level | load 8.2 s (startup + menu cached) |
| Cache cleared → Optimize & Prepare | measured 73.7 Mbps; 145 planned blocks, 140 fetched (139 MiB) in 21 s; **145/145 verified in rclone's cache index** → "Ready to launch" |
| Launch 3, unseen level | load 9.2 s; startup 0.29 s + menu 1.2 s (cold: ~1.1 s + ~10 s); level data streamed |
| Hybrid build + launch 4 | exe/DLLs copied, archives symlinked; load 5.6 s from the local folder |

## Bugs found by testing and fixed

1. **False readiness** — Prepare reported "Ready, 100 % cached" after fetching 0 bytes because in-memory
   "known cached" entries survived a cache clear. Fixed: entries expire, are dropped on unmount, and readiness is
   verified against rclone's on-disk range index.
2. **Prepare hang** — queued items that expired/were cancelled never reported back. Fixed: every unfetched exit
   raises a drop notification; explicit Prepare items do not expire; stuck detection added.
3. **Orphaned rclone pinned the parent's stdout** (test host hang). Fixed: rclone std streams are redirected and drained.
4. **Range index lost on quick quit** — rclone persists it only after handles close + 5 s. Fixed: graceful unmount
   waits for activity to settle.
5. **Startup window measured in wall time** — slow links pushed startup data out of the window. Fixed: game-progress
   time (wall time minus network waits).
6. **Launch-time prefetch of uncertain data hurt slow links** (simulation). Fixed: only consistently seen data
   (confidence ≥ 0.7) is released during a launch, just in time.
7. **Network governor under-estimated link rate** on high-latency single streams. Fixed.
8. **UI**: duplicate resource key crashed startup; Smart Cache preset buttons threw a type error. Both fixed and
   re-verified by UI Automation screenshots.
9. **Installer**: uninstaller could close any CloudPlayX process; message overstated removal. Fixed.

## Notes and failures

- The one failure in the final full run was `Transient…(dropRate: 0.3)`: the random fault injector happened to drop
  no connection in that run (all data was still verified correct), so the "a fault was injected" assertion failed.
  The test now keeps reading until a fault really occurs; re-run passed (2/2).
- Install test used a custom folder; the uninstaller's guard deliberately leaves folders whose name lacks
  "CloudPlayX" (it removed shortcuts and the uninstall entry, and now says so). Default installs are removed fully.
- During development an external, transient system-wide commit-memory exhaustion killed three rclone processes at
  once; this motivated the auto-restart feature (now tested).

## 0.7.0 setup.exe (2026-10-12)

Executed on the same PC (WinFsp already installed) with `CloudPlayX-0.7.0-setup.exe`, silent mode, custom folder:

| Check | Result |
|---|---|
| Install: files, rclone, uninstaller present; product version 0.7.0 | passed |
| Installed app starts (window "CLOUDPLAY X", separate test data folder) | passed |
| Setup while the app is running | refused (exit 1, AppMutex) |
| Setup while an rclone process runs from the install folder (mounted drive) | refused with the "drive still mounted" message (exit 7) |
| Upgrade over an existing install | passed |
| Uninstall removes program files and the *Installed apps* entry, keeps user data | passed |
| WinFsp auto-install from the bundled signed MSI | **not tested**: WinFsp was already installed here; needs a clean PC or VM |