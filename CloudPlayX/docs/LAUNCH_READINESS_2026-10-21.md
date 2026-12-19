# Launch readiness — 2026-10-21

## Decision

Preview only. The promised release (any Steam game, every PC, no stutter, no errors) is not validated and should not be advertised as ready.

## Verified so far

- Existing TeraBox account mounts as T: and Steam recognises T:\SteamLibrary. GTA V Enhanced completed all 99,890,851,584 download bytes, but Steam has not completed verification/installation. An orderly reboot restored T: and preserved download progress.
- 129 unit tests pass. Three native Go package suites pass, including durable metadata failure preservation and hashed progress retention.
- New real-mount validation and final installer observations are recorded after completion below.

## Remaining blockers

- No completed GTA V installation and successful gameplay validation. Ghost of Tsushima black screen remains unverified.
- Live recovery of several old GTA files is reading at roughly 2–8 KiB/s (native counters); uncached gameplay cannot keep up with large asset reads at that rate. Fast Wi-Fi does not remove the cloud-provider bottleneck.
- No independent fresh Windows PC/second-account acceptance test, including sign-in, first WinFsp installation, reboot ordering with Steam, and complete game download/restart recovery.
- Abrupt restart preserves acknowledged native cache checkpoints where supported, but cannot guarantee the exact last in-flight Steam write. Steam owns its own progress reconciliation.
- Cache size is an eviction target; open/dirty files still need local disk space. This is cloud-backed storage, not a physical 1 TB SSD.

## Test requirements before a general public release

Complete at least one large Steam install, pause/resume, orderly client restart, forced worker recovery, reboot and gameplay on both this PC and an independent clean Windows account/PC. Measure cold and warm asset-read performance and frame-time stalls. Resolve the black screen on an unmodified game. Validate capacity handling when uploads are slower than Steam downloads.
