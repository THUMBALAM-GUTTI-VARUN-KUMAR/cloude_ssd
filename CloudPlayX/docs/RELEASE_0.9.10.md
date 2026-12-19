# CLOUDPLAY X 0.9.10

Fixes the measured app/Explorer freeze and stalled Steam cache restoration:

- Starting mounts are durably registered immediately and adopted after a crash instead of starting another worker against the same cache. Starting mounts can also be stopped from Cloud Drives.
- TeraBox uses sequential reads on rclone 1.75.2, avoiding the parallel reader's indefinite wait after an interrupted response.
- Successful retried PUT requests retain valid transaction names; server-side copies reuse completed content without deleting another client's temporary name. Finalization is serialized and completed-upload records follow renames.
- Cloud Drives has Repair stalled Steam recovery and Resume saved writes. Repair stops the worker, preserves incomplete Steam staging data and its exact native range metadata outside the active cache, then remounts. Fully cached writes continue normally. Restore refuses to overwrite newer dirty writes. Disk-flushed intent records roll interrupted moves forward before the native worker starts.

The paused data is under a paused-steam-writes sibling of the mount cache directory. Do not delete this folder while writes are paused. Resuming may make the drive wait for missing cloud data again; pausing does not complete GTA or claim missing bytes are downloaded.

This patch cannot remove TeraBox Free's throughput limits. Cloud-only game launching still requires live verification and is not certified universally compatible or error-free.
