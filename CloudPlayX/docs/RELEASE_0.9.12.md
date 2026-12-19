# CLOUDPLAY X 0.9.12

- Bundles modified rclone `v1.75.2-cloudplayx.1`. Partially cached dirty files are
  completed by the background writeback queue rather than inside file close.
  Reopening cancels background hydration. Missing ranges must be obtained and
  verified before upload; failed reads remain dirty and retryable.
- Interrupted sparse-write recovery uses the same deferred path, allowing the
  mount to become available before slow remote completion finishes.
- Prevents a directory listing started before an upload from repopulating an
  invalidated cache and hiding an already acknowledged file.
- Release packaging verifies the modified native driver's version and SHA256.

Native patch, license and rebuild instructions: `NATIVE_RCLONE.md`.

Validation includes native cache/writeback/downloader suites, a negative control
against unmodified rclone, and byte-for-byte upload/recovery/cold-read checks.
These checks do not establish that GTA V or Ghost of Tsushima has completed a
real installation and successful gameplay session on this PC. Provider failures,
uncached-read latency and game-specific compatibility remain material limits.
