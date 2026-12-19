# CLOUDPLAY X 0.9.9 — blocked-drive recovery

This patch addresses the measured Windows app and Explorer freeze on 2026-10-21. The desktop UI was synchronously waiting in Directory.Exists during Optimize & Prepare. Repeating health timers accumulated blocked workers. All eight default WinFsp dispatchers were occupied by rclone reads and dirty-file closes waiting for missing cloud ranges.

- Cloud metadata checks and executable scanning use dedicated bounded workers. Timeout/cancellation releases the UI without spawning unlimited blocked workers.
- Mount health checks do not overlap. Startup/unmount probes are bounded too.
- Windows mounts request 64 WinFsp dispatchers so a few long reads/closes do not consume every filesystem request thread. This mitigates thread starvation; it does not make provider reads instant or guarantee no stalls.
- Empty Steam staging files are durably represented by zero-length markers, avoiding the TeraBox web uploader's zero-byte rejection.
- Direct launches check cancellation before starting the process; metadata timeouts cannot later start an abandoned launch.

Validation: 118 unit tests passed, including blocked worker timeout/cancellation/recovery, safe mount options and empty-file operations. Two real Windows WinFsp/TeraBox mock chunked-drive integration tests passed (large file upload and exact cold-cache reads).

Limits: rclone may synchronously fetch missing ranges of dirty files before closing them or restoring its cache. Slow/unavailable TeraBox service can still delay these operations. Keep the cache and its metadata: never clear dirty files to repair a drive. This release is not certified error-free or universally game compatible; Ghost's cloud-only black-screen and GTA installation still require separate live validation.
