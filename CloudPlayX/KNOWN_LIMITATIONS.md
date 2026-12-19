# Known limitations

These are real, current limitations — measured or confirmed, not hypothetical.

## Physics of the network

- **Uncached data arrives at internet speed.** 70 Mbps is at most 8.75 MB/s (measured 69.8 Mbps through the mount on
  a 70 Mbps simulated link). No caching or prediction makes a cold read as fast as an SSD. CLOUDPLAY X approaches SSD
  behaviour only for data that is already cached.
- **Prediction does not create bandwidth.** In the simulation benchmarks, a learned profile alone barely changed load
  time while the game itself saturated the link; the large gain came from *Optimize & Prepare*, which downloads the
  startup set **before** launch (simulated at 70 Mbps / 150 ms: 184 s of preparation cut a 236 s load to 76 s; measured with the demo game: a 32 s Prepare cut a 20 s cold load to 7.7 s). Total download time is the
  same; it is moved out of the loading screen.
- **Unseen content streams on demand.** A level never loaded before is not in any profile; its data is fetched when
  the game asks for it (demo game: level phase 7.6 s on a cold cache vs ~0.01 s on SSD).
- **A cache smaller than the working set defeats preparation** (simulated: prepared data was evicted before use).

## rclone / WinFsp behaviour (rclone 1.75.2)

- The cache size limit is **not instantaneous**: open files are never evicted and cleanup runs every poll interval
  (CLOUDPLAY X uses 30 s), so usage can briefly exceed the limit. A 10 % margin is reserved and CLOUDPLAY X pauses its
  own prefetching under disk pressure.
- **Range index persistence:** rclone writes a file's downloaded-range index only after the last handle closes plus
  its 5 s handle-caching delay. After a crash or forced kill, data for files open at that moment stays on disk but is
  treated as uncached and downloaded again. Graceful unmount waits for activity to settle before quitting.
- **First read after reconnecting may fail** for ~5 s (errored handle in rclone's handle cache), then recovers with
  correct data. Errors are always surfaced; data is never fabricated.
- `vfs/stats.inUse` stays at 1 on an idle mount, so idleness is judged from telemetry instead.
- rclone's stats do not separate upload and download speed: **upload speed is shown as Unavailable** (pending upload
  count is shown).
- **`vfs/forget` does not re-read folders that were already listed** (measured): files added to the cloud by other
  programs stayed invisible. **Refresh listing** therefore runs a recursive `vfs/refresh` (one listing call per folder).
- An uncached read during an internet outage takes **about 2 minutes** to fail (rclone and bridge retries) before
  Windows reports an I/O error. Cached data stays readable.
- When an rclone on-the-fly remote's connection parameters change (e.g. a different URL/port), rclone uses a
  different cache sub-folder. Named remotes such as `gdrive:` are stable.
- No NTFS alternate data streams, hard links, ACLs, EFS or reliable cross-process byte-range locking on the drive.
- Windows `DeleteFile` on a read-only mount reports success although the file is not deleted.

## Permanent drives (Keep Cloud SSD Permanent)

- Permanent drives start **after you sign in to Windows**, not before: logins are DPAPI-encrypted for your account and
  drive letters belong to your session. There is no boot-time service.
- The drive appears only once the cloud is reachable (rclone must contact the remote to start); a cold start without
  internet shows the drive as waiting, not as an offline drive with cached data.
- Programs running as administrator generally do not see the drive letter (separate drive maps per token) unless
  Windows' EnableLinkedConnections policy is set; CLOUDPLAY X does not change it. Not yet tested.
- On sign-out Windows ends rclone; data waiting for upload stays in the cache and is uploaded at the next mount.
- Idle detection before an OFF-toggle unmount sees games launched by CLOUDPLAY X, pending uploads and reads in the last
  30 s; a file held open by another program without reading is not detected (rclone 1.75.2 does not report handles).

## Telemetry

- Per-read telemetry comes from rclone's debug log (`-vv`). It is exact (offset, size, rclone's own hit/miss verdict,
  wait time) but costs some CPU and log I/O while profiling is enabled (log rotates at 64 MiB). It can be turned off in
  Settings, which also disables profiles and hit/miss metrics.
- rclone does not record which process issued a read. CLOUDPLAY X separates its own prefetch reads by registering
  each prefetch's byte range and time window; a game read of the same range during that window would be counted as
  prefetch (rare, minor effect on accuracy figures).
- Windows Defender's on-access scan reads the start and end of files when they are opened; on a cold cache these
  reads cause extra downloads. CLOUDPLAY X does not change security settings.
- ETW file I/O tracing was not used: it requires administrator rights, and rclone's log already provides byte-exact
  VFS-level data.

## Games

- **No commercial game has been tested.** Only the DRM-free CPX demo game and Windows console tools were executed.
- Launcher-managed games (Steam, Epic, Ubisoft, Rockstar) generally need their launcher and a local installation;
  CLOUDPLAY X never bypasses ownership checks, DRM or anti-cheat.
- Kernel anti-cheat titles are flagged "Requires local installation".
- "Verified" requires a monitored run of ≥ 60 s; short test programs never become Verified.
- Hybrid mode needs Developer Mode (or admin) for unprivileged symbolic links. Writes into a *symlinked* file go to
  the cloud drive (and fail on read-only mounts); new files and copied files are local.
- Pinning is best effort: rclone evicts by least-recent access, so pinned files are kept "recent" by touching them;
  a budget smaller than the pinned set still evicts.
- **Game-Aware Mode has no real game integration yet.** The pipe protocol, region learning and scheduling are
  implemented and unit-tested with synthetic telemetry only.

## Providers

- **Google Drive** sign-in and mounting were used on this PC with the user's account (not automated). Google OAuth
  apps in *Testing* mode expire refresh tokens after 7 days and allow only listed test users. rclone's shared client is
  rate limited (measured: dozens of "Rate limited" back-offs of up to 17 s, which made the drive appear to freeze).
- **TeraBox official Open Platform** needs developer credentials from TeraBox (client_id, client_secret,
  private_secret for approved apps). This user has none.
- **Unofficial website connection** (Part 2): the user signs in to the TeraBox website inside CLOUDPLAY X and the
  bridge uses the website's own interface with that session. TeraBox's terms forbid non-public interfaces, so TeraBox
  may restrict an account that uses it. The account owner accepted this risk explicitly (2026-10-19). It does not
  solve captchas or get around rate or plan limits. When TeraBox ends the session or asks for verification, the drive
  reports errors until the user signs in again.
- The website connection is built from reviewed third-party source (rclone-extra's TeraBox backend), not from TeraBox
  documentation. It has been verified **only against a mock of that interface**. Run `cpx terabox-probe` on the real
  account to measure speed, Range behaviour, errors and limits.
- TeraBox Free: **4 GB per file**. TeraBox drives store larger files as parts of 1 GiB (chunked storage, chosen by the
  account owner). The total quota still applies to every part.
- **Measured TeraBox Free download speed: about 1 MB/s (~8 Mbps) for the whole account** (2026-10-19). 1 stream gave
  0.75 MB/s, and 4, 8 and 16 parallel streams gave 0.99, 0.92 and 1.06 MB/s. At 8 streams TeraBox started resetting
  connections. A single long connection was once seen slowing to ~14 KB/s; the bridge now replaces a connection that
  stalls for 20 s or stays below 32 KB/s for 15 s, continuing at the exact offset. Consequences:
  - A 140 GB game takes about **39 hours** to download completely and about **6–8 hours** to upload (measured 4.8–7.0 MB/s).
  - **Streaming an AAA game live from a free account is not smooth.** Games must be played from data downloaded
    beforehand (Prepare for smooth play, or Fully cached). A working set of 10 GB takes about 3 hours to prepare.
  - TeraBox Premium is reported (by the rclone-extra project, not measured here) to be around 8 MB/s.
- The official API exposes only the app folder `/From: Other Applications/<App>/`. The website connection uses the
  folder `/CLOUDPLAY X` (configurable) and never touches files outside it.
- The website interface does not accept empty (0-byte) files; the bridge refuses them with an error (HTTP 501), so
  rclone keeps them in its cache instead of pretending they were uploaded.
- TeraBox has no partial-update API: changing a file re-uploads it completely, and uploads are staged on the cache
  drive first (a file being uploaded briefly needs its size twice).
- The TeraBox bridge runs as a separate background process (`cpx terabox-bridge`) on 127.0.0.1 with a random
  password; it stops with the last TeraBox drive.
- OneDrive, Dropbox, S3 and NAS work through rclone but are untested by CLOUDPLAY X.

## Game installation

- **Steam and similar launchers cannot reliably install onto a cloud drive** (Steam download to the Google Drive drive
  got stuck in the user's test). Install locally, then use *Import installed game to cloud* for games that start
  without their launcher.
- Importing re-uploads whole files when they change; patch locally and import again.
- Imports to TeraBox verify sizes only unless *Full verification* is chosen (which downloads everything again).
## Packaging

- `CloudPlayX-0.8.0-setup.exe` is a per-user installer that installs the official signed WinFsp package when it is
  missing. Install, upgrade and uninstall were verified on the development PC only; the WinFsp auto-install path was
  not exercised (WinFsp was already present).
- The binaries are not code-signed; Windows SmartScreen shows "Windows protected your PC" (More info → Run anyway).