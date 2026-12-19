# CLOUDPLAY X 0.9.14

Finishes the upload-queue work started in 0.9.13 and fixes problems found while reviewing it.

- **Partly cached files no longer block every upload.** The bundled rclone (`v1.75.2-cloudplayx.2`) keeps half of its
  upload workers for files that are fully cached; the other half may wait for cloud reads that complete partly cached
  files. TeraBox drives now mount with `--transfers 8` (4 + 4). Measured on 2026-10-21 with 0.9.13: four old GTA V
  files waited on TeraBox reads at ~17 KB/s, all four workers were taken, 59 finished files queued, no upload for
  20 minutes, and D: lost ~9 MB/s while Steam kept downloading.
- **Paused Steam writes are merged, not refused.** When Steam had written to a paused file again, resuming used to stop
  with "newer pending writes"; the paused bytes then never reached the cloud while Steam counted them as written. They
  are now merged into the newer version wherever it has no bytes of its own (newer bytes always win; crash-safe; the
  paused copy is kept as a backup). New command for support: `cpx repair-paused` (only while no drive is running).
- Upload staging that runs out of space removes its partial copy before answering, so a retry never sees it.
- The release build now finds the checksum file of the bundled rclone (`tools/rclone/SHA256SUMS.cloudplayx.2`).

## Validation (2026-10-21)

- 128/128 unit tests, three runs in a row.
- rclone patch: `go test ./vfs/vfscache ./vfs/vfscache/writeback` pass; binary rebuilt from the tested source
  (SHA256 `466bce1306a447318a5f51e6a8450dfc29d81fe5f35227a5a32e633093c79d2b`).
- Real WinFsp mounts with the simulated TeraBox: all 5 TeraBoxChunkedDrive tests and all 7 Persistence tests pass,
  including "slow cold recovery leaves capacity for new download uploads" (a finished file uploads within 15 s while
  four partly cached files wait on a 0.01 Mbps cloud, and all four end byte-exact).
- Test notes: the integration tests must run with the driver named `rclone.exe` (the app recognises its mounts by
  process name); writes in tests use raw handles, because a buffered `FileStream` read the whole cold file first.
- Live: installed over 0.9.13 with Steam frozen (not closed); the five paused GTA V writes were restored (two merged);
  T: mounted in 14 s with `--transfers 8`.

Not verified: GTA V finishing its download and launching; a clean install on another PC. TeraBox's free plan still
limits downloads (games cannot start from uncached cloud data while the account is throttled).
